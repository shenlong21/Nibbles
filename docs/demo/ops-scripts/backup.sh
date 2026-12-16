#!/usr/bin/env bash
# Copies a folder's logs older than a day into a dated archive before they are rotated.
# A made-up script for Nibbles' pictures: run it only on a folder of your own.
set -euo pipefail

source_dir="${1:-/var/log/nginx}"
archive_dir="${2:-/srv/archive}"
stamp="$(date +%Y-%m-%d)"

echo "Backing up logs from ${source_dir} to ${archive_dir}"
mkdir -p "${archive_dir}"

files=()
while IFS= read -r -d '' file; do
    echo "  adding ${file}"
    files+=("${file}")
done < <(find "${source_dir}" -name '*.log' -mtime +1 -printf '%P\0')
count=${#files[@]}

if [[ ${count} -eq 0 ]]; then
    echo "Nothing older than a day; nothing to do."
    exit 0
fi

tar -czf "${archive_dir}/logs-${stamp}.tar.gz" -C "${source_dir}" -- "${files[@]}"
echo "Wrote ${archive_dir}/logs-${stamp}.tar.gz (${count} files)"
