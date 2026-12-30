#!/usr/bin/env bash
# Günlük kaydını is-gunlugu dalına gönderir. Aynı anda iki push gelirse yeniden dener; kayıt kaybolmaz.
set -euo pipefail
git config user.name "github-actions[bot]"
git config user.email "41898282+github-actions[bot]@users.noreply.github.com"
klasor="$(mktemp -d)/gunluk"

for deneme in 1 2 3 4 5 6; do
  git worktree remove --force "$klasor" 2>/dev/null || true
  git branch -D gunluk-gecici 2>/dev/null || true
  if git ls-remote --exit-code --heads origin is-gunlugu >/dev/null; then
    git fetch -q origin +is-gunlugu:refs/remotes/origin/is-gunlugu
    git worktree add -q -b gunluk-gecici "$klasor" origin/is-gunlugu
  else
    bos=$(git commit-tree "$(git hash-object -t tree -w /dev/null)" -m "Günlük: başlangıç")
    git worktree add -q -b gunluk-gecici "$klasor" "$bos"
  fi
  python3 Tools/IsGunlugu/gunluk.py "$klasor/GUNLUK.md"
  git -C "$klasor" add GUNLUK.md
  git -C "$klasor" commit -q -m "Günlük: $DAL dalına yeni iş geldi"
  if git -C "$klasor" push -q origin HEAD:refs/heads/is-gunlugu; then
    exit 0
  fi
  sleep $((deneme * 2))
done
echo "Günlük yazılamadı" >&2
exit 1
