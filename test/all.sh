# Every test, at the same time. Run in Git Bash from the project folder.
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Test || exit 1
bad=0; test/Test.exe click || bad=1; pids=(); mkdir -p test/pictures; for t in "" broken refused late "whole test/pictures" "window test/pictures"; do timeout 55 test/Test.exe $t & pids+=($!); done
for p in "${pids[@]}"; do wait $p || bad=1; done; rm -f test/PretendGame*.exe test/Test.exe; cp test/pictures/pinned.png test/pictures/unclear.png "${1:-/dev/null}" 2>/dev/null; rm -rf test/pictures test/settings.txt; exit $bad
