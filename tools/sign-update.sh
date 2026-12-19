#!/usr/bin/env bash
set +x
set -euo pipefail
fail() { echo "$1" >&2; exit 1; }

key=${SPEEDGATE_SIGNING_KEY:-}
unset SPEEDGATE_SIGNING_KEY
version=${1:?version}
hash=${2:?sha256}
[[ $version =~ ^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$ && $hash =~ ^[0-9a-f]{64}$ ]] || fail 'Invalid metadata'
public=$(sed -n 's/^    private const string PublicKey = "\([^"]*\)";$/\1/p' src/SpeedGate.Core/UpdateSignature.cs)
[[ $public =~ ^[A-Za-z0-9+/]+=*$ ]] || fail 'Missing embedded key'
payload="SpeedGate-win-x64|$version|$hash"

if [[ ${3:-} == --verify ]]; then
    signature=${4:?signature}
else
    [[ -n $key ]] || fail 'Missing signing key'
    # 로컬 경로 입력은 유지하되 CI에서는 PEM 원문만 받는다.
    if [[ ${GITHUB_ACTIONS:-} != true && $key != *'-----BEGIN '* ]]; then
        key=$(cat -- "$key" 2>/dev/null) || fail 'Cannot read signing key'
    fi
    key=${key//$'\r'/}
    pem='^[[:space:]]*-----BEGIN ((EC )?PRIVATE KEY)-----[[:space:]A-Za-z0-9+/=]+-----END \1-----[[:space:]]*$'
    [[ $key =~ $pem ]] || fail 'Invalid private PEM'
    printf '%s\n' "$key" | openssl pkey -passin pass: -check -noout >/dev/null 2>&1 || fail 'Invalid private key'
    actual=$(printf '%s\n' "$key" | openssl pkey -passin pass: -pubout -outform DER 2>/dev/null | openssl base64 -A) || fail 'Key import failed'
    [[ $actual == "$public" ]] || fail 'Signing key mismatch'
    signature=$(printf '%s\n' "$key" | openssl dgst -sha256 -sign /dev/stdin -passin pass: <(printf %s "$payload") 2>/dev/null | openssl base64 -A) || fail 'Signing failed'
    unset key
fi

verify() {
    printf %s "$1" | openssl dgst -sha256 \
        -verify <(printf %s "$public" | openssl base64 -d -A | openssl pkey -pubin -inform DER) \
        -signature <(printf %s "$signature" | openssl base64 -d -A)
}
verify "$payload" >/dev/null || fail 'Signature verification failed'
if result=$(verify "${payload}0" 2>/dev/null) || [[ $result != 'Verification failure' ]]; then
    fail 'Tamper test failed'
fi
printf '%s|%s\n' "$payload" "$signature"
