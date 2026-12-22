#!/usr/bin/env bash
# 为 GitHub Release 生成各平台更新 Manifest（JSON）。
# 用法：generate-manifest.sh <版本号(如 v0.1.0)>
# 依据实际构建产物计算 sha256 与 fileSize；downloadUrl 按 GitHub Releases 规范推断。
set -euo pipefail

VERSION="${1:?缺少版本号}"
TAG="${VERSION}"
VER="${VERSION#v}"
OWNER="${GITHUB_REPOSITORY_OWNER:-MCsanbu}"
REPO="${GITHUB_REPOSITORY#*/}"
REPO="${REPO:-Secret-Note}"

RELEASE_DATE="$(date -u +%Y-%m-%d)"

# 平台 -> 产物文件（相对 artifacts 目录）
declare -A FILES=(
  ["Windows-x64"]="windows-x64/Secret-Note-v${VER}-win-x64.zip"
  ["Linux-x64"]="linux-x64/Secret-Note-v${VER}-amd64.deb"
  ["Android"]="android/Secret-Note-v${VER}.apk"
)

for platform in "Windows-x64" "Linux-x64" "Android"; do
  file="${FILES[$platform]}"
  [ -f "artifacts/${file}" ] || { echo "跳过 ${platform}：未找到 artifacts/${file}"; continue; }

  sha256="$(sha256sum "artifacts/${file}" | awk '{print $1}')"
  size="$(stat -c%s "artifacts/${file}")"
  base="$(basename "${file}")"

  cat > "manifest-${platform,,}.json" <<EOF
{
  "version": "${VER}",
  "channel": "Stable",
  "releaseDate": "${RELEASE_DATE}",
  "minimumSupportedVersion": "${VER}",
  "platform": "${platform}",
  "downloadUrl": "https://github.com/${OWNER}/${REPO}/releases/download/${TAG}/${base}",
  "sha256": "${sha256}",
  "fileSize": ${size},
  "releaseNotes": "",
  "mandatory": false
}
EOF
  echo "已生成 manifest-${platform,,}.json"
done
