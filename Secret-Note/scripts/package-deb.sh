#!/usr/bin/env bash
# 把 Secret-Note 的 linux-x64 自包含发布目录打包为 Debian DEB。
# 用法：package-deb.sh <版本号(如 v0.1.0 或 0.1.0)> <发布目录>
set -euo pipefail

VERSION="${1:?缺少版本号}"
PUBLISH_DIR="${2:?缺少发布目录}"

# 去掉前缀 v（Debian 版本号不含 v）。
PKG_VERSION="${VERSION#v}"
DEB_NAME="Secret-Note-v${PKG_VERSION}-amd64.deb"

PKG_ROOT="$(mktemp -d)/secret-note"
INSTALL_DIR="${PKG_ROOT}/usr/lib/secret-note"

mkdir -p "${INSTALL_DIR}" "${PKG_ROOT}/DEBIAN" "${PKG_ROOT}/usr/bin"

cp -a "${PUBLISH_DIR}/." "${INSTALL_DIR}/"

# 主程序符号链接到 /usr/bin。
ln -sf /usr/lib/secret-note/SecretNote.App "${PKG_ROOT}/usr/bin/secret-note"

cat > "${PKG_ROOT}/DEBIAN/control" <<EOF
Package: secret-note
Version: ${PKG_VERSION}
Section: office
Priority: optional
Architecture: amd64
Depends: libc6
Maintainer: Secret-Note Contributors <secret-note@example.com>
Description: Secret-Note 跨平台文档阅读、书写、批注与演示工具
 Secret-Note 是一款以文档为中心的跨平台软件，提供统一的文档阅读、
 手写批注与演示体验。支持 PDF、图片与 Office 文档（通过 LibreOffice）。
EOF

dpkg-deb --build "${PKG_ROOT}" "${DEB_NAME}" >/dev/null
echo "已生成 ${DEB_NAME}"

rm -rf "$(dirname "${PKG_ROOT}")"
