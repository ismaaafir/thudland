#!/bin/bash
# Runs on the CI machine: soak.sh <apk> <seconds> <width> <height> <name>. Results go to ./soak-<name>/
APK=$1; T=$2; W=$3; H=$4; O=soak-$5; P=online.vibeskill.ragdoll.sandbox; mkdir -p $O
say() { echo "$*" | tee -a $O/report.txt; }
adb wait-for-device; adb shell wm size ${W}x${H}; adb shell settings put system accelerometer_rotation 0
adb install -r $APK > /dev/null || { say "install failed"; exit 1; }
adb push Tools/Soak/play.sh /data/local/tmp/play.sh; adb logcat -G 16M; adb logcat -c
adb shell cmd connectivity airplane-mode enable; sleep 3
say "$5: $(adb shell getprop ro.product.model), Android $(adb shell getprop ro.build.version.release), ${W}x${H}, $(adb shell cat /proc/meminfo | head -1)"
say "$(adb shell am start -W -n $P/com.unity3d.player.UnityPlayerGameActivity | grep -E 'TotalTime|LaunchState' | tr '\n' ' ')"; sleep 40
if [ $((W * 16)) -le $((H * 9)) ]; then S=$((W * 1000 / 1080)); else S=$((H * 1000 / 1920)); fi
X() { echo $(( W / 2 + ($1 - 540) * S / 1000 )); }; C() { echo $(( H / 2 + ($1 - 960) * S / 1000 )); }; B() { echo $(( H - (1920 - $1) * S / 1000 )); }
adb exec-out screencap -p > $O/00_age.png
adb shell input tap $(X 540) $(C 793); sleep 2; adb shell input tap $(X 540) $(C 1360); sleep 2; adb shell input tap $(X 790) $(C 1360); sleep 8
adb exec-out screencap -p > $O/01_title.png; adb shell input tap $(X 540) $(B 1600); sleep 8; adb exec-out screencap -p > $O/02_play.png
PID=$(adb shell pidof $P); say "process $PID, start of play $(date -u +%H:%M:%S)"
adb shell "nohup sh /data/local/tmp/play.sh $T $W $H > /dev/null 2>&1 &"
for i in $(seq 1 $((T / 120))); do
  adb shell dumpsys SurfaceFlinger --timestats -clear -enable > /dev/null; sleep 112
  f=$(adb shell dumpsys SurfaceFlinger --timestats -dump | grep -A40 ragdoll | grep -m1 averageFPS | tr -dc '0-9.'); m=$(adb shell dumpsys meminfo $P | grep 'TOTAL PSS' | awk '{print int($3/1024)}')
  say "minute $((i * 2)): process $(adb shell pidof $P), $m MB, $f fps, crashes $(adb logcat -b crash -d | grep -c "$P"), not responding $(adb logcat -d | grep -c "ANR in $P"), exceptions $(adb logcat -d | grep -E ' [EW] Unity' | grep -c 'Exception')"
  adb exec-out screencap -p > $O/m$(printf %02d $((i * 2))).png
done
sleep 10; say "end: process $(adb shell pidof $P) (same as at the start: $([ "$(adb shell pidof $P)" = "$PID" ] && echo yes || echo NO)), $(adb shell cat /data/local/tmp/played.txt)"
adb logcat -d | grep -E "Thudland\]|Exception|FATAL|ANR in" | cut -c1-220 | sort -k6 -u | tail -60 > $O/log.txt
exit 0
