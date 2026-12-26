#!/bin/bash
# Speed test on Google's real phones (Firebase Test Lab, free plan: 5 real-phone runs a day). Run in Cloud Shell.
#   bash lab.sh list                     -> the real phones on offer
#   bash lab.sh run <model> <version>    -> plays the test build there and prints the measured numbers
P=tp5rssp2; cd ~; 
case "$1" in
list) gcloud firebase test android models list --project $P --filter="form=PHYSICAL" --format="value(id,manufacturer,name,supportedVersionIds.list(),performanceClass)" ;;
get) rm -rf ot; git clone -q --depth 1 -b out-test https://github.com/ismaaafir/thudland ot && ls -la ot/*.aab ;;
run) gcloud firebase test android run --quiet --project $P --type game-loop --app "$(ls ot/*.aab)" --device model=$2,version=$3,orientation=portrait --timeout 300s --no-record-video 2>&1 | tee run-$2.log
  b=$(grep -oE 'storage/browser/[^]]+' run-$2.log | head -1 | sed 's#storage/browser/##')
  gsutil -q cat "gs://$b**/logcat" 2>/dev/null | grep -E 'ThudLoop|FATAL|ANR in online' | sed 's/.*\[ThudLoop\]/#/' | tee num-$2.txt ;;
esac
