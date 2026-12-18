#!/usr/bin/env bash
# 검증한 Windows 자산의 SHA-256과 버전을 서명한다. 개인키는 저장소 외부에서만 사용한다.
set -euo pipefail
version=${1:?version}
hash=${2:?sha256}
key=${SPEEDGATE_SIGNING_KEY:?missing signing key}
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ && "$hash" =~ ^[0-9a-f]{64}$ ]]
public=$(openssl pkey -in "$key" -pubout -outform DER | openssl base64 -A)
grep -Fq "PublicKey = \"$public\"" src/SpeedGate.Core/UpdateSignature.cs
payload="SpeedGate-win-x64|$version|$hash"
signature=$(printf %s "$payload" | openssl dgst -sha256 -sign "$key" | openssl base64 -A)
printf '%s|%s\n' "$payload" "$signature"
