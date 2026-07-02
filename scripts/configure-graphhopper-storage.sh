#!/usr/bin/env bash
# Configure GraphHopper Azure Files mount on a Container Apps Environment.
# Azure only allows AccountKey updates on an existing mount, so this script
# creates the mount when missing and updates the key when it already exists.
set -euo pipefail

configure_graphhopper_storage() {
  configure_container_file_share "$1" "$2" "$3" "$4" graphhopper-data graphhopper-fileshare
}

configure_photon_storage() {
  configure_container_file_share "$1" "$2" "$3" "$4" photon-data photon-fileshare
}

configure_container_file_share() {
  local resource_group="$1"
  local environment_name="$2"
  local storage_account="$3"
  local storage_key="$4"
  local share_name="$5"
  local mount_name="$6"

  if [[ -z "$environment_name" || -z "$storage_account" || -z "$storage_key" ]]; then
    echo "configure_container_file_share: missing required argument" >&2
    return 1
  fi

  echo "Configuring Container Apps file share mount '$mount_name' on $environment_name..."

  if az containerapp env storage show \
    --resource-group "$resource_group" \
    --name "$environment_name" \
    --storage-name "$mount_name" \
    --output none 2>/dev/null; then
    echo "  Mount already exists — skipping (Azure only permits key-only updates via API)."
    return 0
  fi

  echo "  Creating new file share mount."
  az containerapp env storage set \
    --resource-group "$resource_group" \
    --name "$environment_name" \
    --storage-name "$mount_name" \
    --azure-file-account-name "$storage_account" \
    --azure-file-account-key "$storage_key" \
    --azure-file-share-name "$share_name" \
    --access-mode ReadWrite \
    --output none
}

if [[ "${BASH_SOURCE[0]}" == "${0}" ]]; then
  configure_graphhopper_storage "$@"
fi
