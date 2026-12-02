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
bad=$(git ls-files | grep -Ei '^(Library|Temp|Obj|Logs|UserSettings|Build|Builds|MemoryCaptures|Recordings|\.vs|\.vscode|\.idea)/|^[^/]+\.(csproj|sln|slnx)$|^DotNet/.*/(bin|obj)/' || true)
[ -z "$bad" ] || err "Generated files are committed (remove them and fix .gitignore):"$'\n'"$bad"

# 3. Every asset under Assets/ has a .meta, and every .meta has its asset.
IFS=$'\n' # split lists on newlines only, so paths with spaces stay whole
tracked=$(git ls-files Assets)
dirs=$(echo "$tracked" | grep -v '\.meta$' | sed 's|/[^/]*$||' | sort -u | grep -v '^Assets$' || true)
# include parent dirs of nested paths
alldirs=$(for d in $dirs; do p="$d"; while [ "$p" != "Assets" ] && [ "$p" != "." ]; do echo "$p"; p=$(dirname "$p"); done; done | sort -u)
for f in $(echo "$tracked" | grep -v '\.meta$') $alldirs; do
  grep -qxF "$f.meta" <<< "$tracked" || err "Missing .meta for $f"
done
for m in $(echo "$tracked" | grep '\.meta$'); do
  a="${m%.meta}"
  grep -qxF "$a" <<< "$tracked" || grep -qxF "$a" <<< "$alldirs" || err "Orphan .meta (asset is gone): $m"
done
unset IFS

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
