#!/bin/bash
# Plays the test ads by themselves (never taps an ad), then opens Google's Ad Inspector and photographs it.
P=online.vibeskill.ragdoll.sandbox; A=$P/com.unity3d.player.UnityPlayerGameActivity; mkdir -p res
adb wait-for-device; adb shell wm size 540x960; adb shell wm density 210; adb install -r -g "$1"; adb logcat -G 16M
adb shell settings put secure immersive_mode_confirmations confirmed; adb shell settings put global hide_error_dialogs 1; sleep 75; adb logcat -c      # a freshly started phone changes its settings for a minute
shot() { adb exec-out screencap -p > res/$1.png; }
adb shell am start -W -a com.google.intent.action.TEST_LOOP -c android.intent.category.DEFAULT -t application/javascript -n $A --ei scenario 3 --ei thud_rounds 1 --ei thud_gfx 4
for i in $(seq 1 90); do sleep 6; adb shell dumpsys activity activities | grep -m1 topResumed | grep -q "com.unity3d.ads" && shot unity$i; adb logcat -d | grep -q "ads test finished" && break; done
adb logcat -d > res/full1.txt; grep -E 'Thudland\]|ThudLoop|FATAL|Fatal signal|ANR in|UnityAds *:' res/full1.txt | grep -v 'WM-Worker' | cut -c7-300 > res/report.txt
adb shell am force-stop $P; adb shell pm clear $P; adb logcat -c
adb shell am start -W -n $A --ei thud_inspector 1; sleep 20
adb shell "input tap 270 396; sleep 1; input tap 270 680; sleep 1; input tap 395 680"      # age 25, OK
sleep 45; shot insp1; adb shell uiautomator dump /sdcard/i.xml; adb pull /sdcard/i.xml res/insp1.xml
adb logcat -d | grep -E 'Thudland\]|FATAL|nspector' | cut -c7-300 > res/inspector.txt
exit 0
