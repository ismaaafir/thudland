#!/bin/bash
# Speed test on Google's real phones (Firebase Test Lab, free plan: 5 real-phone runs a day). Run in Cloud Shell.
#   bash lab.sh list                        -> the real phones on offer
#   bash lab.sh get                         -> fetches the test build
#   bash lab.sh run <model> <version>       -> plays it there, prints the measured numbers
#   bash lab.sh long model:version ...      -> 25 minutes of play on each phone
#   bash lab.sh ads model:version ...       -> test ads (Google samples + Unity test mode) on each phone
#   bash lab.sh all model:version ...       -> several phones at the same time
P=tp5rssp2; cd ~
run() {
  gcloud firebase test android run --quiet --project $P --type game-loop --scenario-numbers 1 --app "$(ls ot/*.aab)" --device model=$1,version=$2,orientation=portrait --timeout 480s --no-record-video > run-$1.log 2>&1
  b=$(grep -oE 'storage/browser/[^] ]+' run-$1.log | head -1 | sed 's#storage/browser/##')
  gsutil -q cat "gs://$b**/logcat" 2>/dev/null > cat-$1.txt
  { grep -E '\[ThudLoop\]' cat-$1.txt | sed 's/.*\[ThudLoop\]//' ; grep -E 'FATAL EXCEPTION|ANR in online|Fatal signal' cat-$1.txt | cut -c1-160; } > num-$1.txt
}
case "$1" in
long) shift; for d in "$@"; do m=${d%%:*}; ( gcloud firebase test android run --quiet --project $P --type game-loop --scenario-numbers 2 --app "$(ls ot/*.aab)" --device model=$m,version=${d##*:},orientation=portrait --timeout 30m --no-record-video > long-$m.log 2>&1
  b=$(grep -oE 'storage/browser/[^] ]+' long-$m.log | head -1 | sed 's#storage/browser/##'); gsutil -q cat "gs://$b**/logcat" 2>/dev/null > lcat-$m.txt; { grep -E '\[ThudLoop\]' lcat-$m.txt | sed 's/.*\[ThudLoop\]//'; grep -E 'FATAL EXCEPTION|ANR in online|Fatal signal' lcat-$m.txt | cut -c1-160; } > lnum-$m.txt ) & done; wait; for d in "$@"; do m=${d%%:*}; echo "== $m"; grep -E 'Passed|Failed|ERROR|Inconclusive' long-$m.log | head -3 | cut -c1-200; cat lnum-$m.txt; done ;;
ads) shift; for d in "$@"; do m=${d%%:*}; ( gcloud firebase test android run --quiet --project $P --type game-loop --scenario-numbers 3 --app "$(ls ot/*.aab)" --device model=$m,version=${d##*:},orientation=portrait --timeout 15m > ads-$m.log 2>&1
  b=$(grep -oE 'storage/browser/[^] ]+' ads-$m.log | head -1 | sed 's#storage/browser/##'); gsutil -q cat "gs://$b**/logcat" 2>/dev/null > acat-$m.txt; { grep -E '\[ThudLoop\]|\[Thudland\] ad' acat-$m.txt | sed 's/.*Unity *: *//'; grep -E 'FATAL EXCEPTION|ANR in online|Fatal signal' acat-$m.txt | cut -c1-160; } > anum-$m.txt ) & done; wait; for d in "$@"; do m=${d%%:*}; echo "== $m"; grep -E 'Passed|Failed|ERROR|Inconclusive' ads-$m.log | head -3 | cut -c1-200; cat anum-$m.txt; done ;;
list) gcloud firebase test android models list --project $P --filter="form=PHYSICAL" --format="value(id,manufacturer,name,supportedVersionIds.list())" ;;
get) rm -rf ot; git clone -q --depth 1 -b out-test https://github.com/ismaaafir/thudland ot; ls -la ot/*.aab ;;
run) run $2 $3; tail -8 run-$2.log; cat num-$2.txt ;;
all) shift; for d in "$@"; do run ${d%%:*} ${d##*:} & done; wait; for d in "$@"; do m=${d%%:*}; echo "== $m"; grep -E 'Passed|Failed|ERROR|Inconclusive' run-$m.log | head -3 | cut -c1-200; cat num-$m.txt; done ;;
esac
