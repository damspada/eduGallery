#!/bin/bash
# Applies the S5 pack of Naomie to a clone of the repository.
set -e
REPO=${1:?usage: bash apply.sh /path/to/eduGallery}
HERE=$(cd "$(dirname "$0")" && pwd)
cd "$REPO"
if [ -n "$(git status --porcelain)" ]; then echo "The repository has changes that are not committed. Commit or discard them first."; exit 1; fi
git checkout main
git pull
git checkout -b feature/naomie-s5

# commit 1
if [ -d "$HERE/commit_1/files" ]; then cp -R "$HERE/commit_1/files/." .; fi
if [ -f "$HERE/commit_1/DELETE.txt" ]; then while IFS= read -r f; do git rm -q -- "$f"; done < "$HERE/commit_1/DELETE.txt"; fi
git add -A
git commit -q -m "Add Impressionism puzzle content: paint pots, patches, hidden details, Thinker pieces"
echo "commit 1 done"

# commit 2
if [ -d "$HERE/commit_2/files" ]; then cp -R "$HERE/commit_2/files/." .; fi
if [ -f "$HERE/commit_2/DELETE.txt" ]; then while IFS= read -r f; do git rm -q -- "$f"; done < "$HERE/commit_2/DELETE.txt"; fi
git add -A
git commit -q -m "Add Modern Art puzzle content: cubist tiles, targets, paint balls"
echo "commit 2 done"

echo "All done. Now: git push -u origin feature/naomie-s5, then open a pull request and merge it."
