#!/usr/bin/env bash
set -euo pipefail

REPO="imgold2023-dot/quota-capsule"
ASSET="QuotaCapsule-macOS-arm64.zip"
SHA_ASSET="${ASSET}.sha256"
INSTALL_DIR="/Applications"
APP_NAME="QuotaCapsule.app"

echo "==> Installing Quota Capsule for macOS (Apple Silicon)..."

TMP_DIR="$(mktemp -d)"
trap 'rm -rf "$TMP_DIR"' EXIT

BASE_URL="https://github.com/${REPO}/releases/latest/download"
echo "==> Downloading ${ASSET} and SHA256 checksum..."
curl -fsSL "${BASE_URL}/${ASSET}" -o "${TMP_DIR}/${ASSET}"
curl -fsSL "${BASE_URL}/${SHA_ASSET}" -o "${TMP_DIR}/${SHA_ASSET}"

echo "==> Verifying SHA256 checksum..."
(cd "$TMP_DIR" && shasum -a 256 -c "$SHA_ASSET")

echo "==> Installing ${APP_NAME} to ${INSTALL_DIR}..."
pkill -x QuotaCapsule >/dev/null 2>&1 || true
rm -rf "${INSTALL_DIR}/${APP_NAME}"
ditto -x -k "${TMP_DIR}/${ASSET}" "${INSTALL_DIR}"
xattr -dr com.apple.quarantine "${INSTALL_DIR}/${APP_NAME}" >/dev/null 2>&1 || true

echo "==> Launching Quota Capsule..."
open "${INSTALL_DIR}/${APP_NAME}"
echo "✅ Done! Look for the live quota ring in your macOS Menu Bar and Dynamic Notch."
