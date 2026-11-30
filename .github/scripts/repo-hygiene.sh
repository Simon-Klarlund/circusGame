#!/usr/bin/env bash
# Repo hygiene checks for the Unity project. Runs in CI and locally (Git Bash on Windows).
# Usage: bash .github/scripts/repo-hygiene.sh
set -uo pipefail
cd "$(git rev-parse --show-toplevel)"
fail=0
err() { echo "::error::$*"; fail=1; }

# 1. Unity project must sit at the repo root.
for d in Assets Packages ProjectSettings; do
  [ -d "$d" ] || err "Missing $d/ at repo root. The Unity project must live at the root."
done

# 2. No cache or generated files committed.
bad=$(git ls-files | grep -Ei '^(Library|Temp|Obj|Logs|UserSettings|Build|Builds|MemoryCaptures|Recordings|\.vs|\.vscode|\.idea)/|\.(csproj|sln|slnx)$' || true)
[ -z "$bad" ] || err "Generated files are committed (remove them and fix .gitignore):"$'\n'"$bad"

# 3. Every asset under Assets/ has a .meta, and every .meta has its asset.
tracked=$(git ls-files Assets)
dirs=$(echo "$tracked" | grep -v '\.meta$' | sed 's|/[^/]*$||' | sort -u | grep -v '^Assets$' || true)
# include parent dirs of nested paths
alldirs=$(for d in $dirs; do p="$d"; while [ "$p" != "Assets" ] && [ "$p" != "." ]; do echo "$p"; p=$(dirname "$p"); done; done | sort -u)
# Set comparison with sort/comm instead of `echo "$tracked" | grep -q` per file: with
# pipefail, grep -q exiting early makes echo die of SIGPIPE once the list is bigger than
# the pipe buffer, which reported every file as missing and every .meta as orphaned.
need=$( { echo "$tracked" | grep -v '\.meta$'; echo "$alldirs"; } | sed '/^$/d; s/$/.meta/' | LC_ALL=C sort -u)
have=$(echo "$tracked" | grep '\.meta$' | LC_ALL=C sort -u)
while IFS= read -r m; do
  [ -n "$m" ] && err "Missing .meta for ${m%.meta}"
done <<< "$(LC_ALL=C comm -23 <(echo "$need") <(echo "$have"))"
while IFS= read -r m; do
  [ -n "$m" ] && err "Orphan .meta (asset is gone): $m"
done <<< "$(LC_ALL=C comm -13 <(echo "$need") <(echo "$have"))"

# 4. Files that .gitattributes routes through LFS must be LFS pointers, not raw binaries.
if command -v git-lfs >/dev/null 2>&1 || git lfs version >/dev/null 2>&1; then
  missing=$(git lfs ls-files -n 2>/dev/null | sort)
  should=$(git ls-files | git check-attr --stdin filter | awk -F': ' '$3=="lfs"{print $1}' | sort)
  notlfs=$(comm -13 <(echo "$missing") <(echo "$should") | sed '/^$/d')
  [ -z "$notlfs" ] || err "These files should be in Git LFS but were committed as normal git blobs:"$'\n'"$notlfs"
else
  echo "git-lfs not installed; skipping LFS check"
fi

[ $fail -eq 0 ] && echo "Repo hygiene: all checks passed."
exit $fail
