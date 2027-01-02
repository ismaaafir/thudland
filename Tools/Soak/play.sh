#!/system/bin/sh
# Random play on the device: play.sh <seconds> <width> <height>. Buttons sit where the 1080x1920 layout puts them.
W=$2; H=$3; E=$(( $(date +%s) + $1 )); n=0
if [ $((W * 16)) -le $((H * 9)) ]; then S=$((W * 1000 / 1080)); else S=$((H * 1000 / 1920)); fi
X() { echo $(( W / 2 + ($1 - 540) * S / 1000 )); }          # from the middle
Y() { echo $(( H - (1920 - $1) * S / 1000 )); }             # from the bottom edge
R() { echo $(( W - (1080 - $1) * S / 1000 )); }             # from the right edge
r() { echo $(( $1 + RANDOM % ($2 - $1) )); }
while [ $(date +%s) -lt $E ]; do
  n=$((n+1)); a=$((RANDOM % 30))
  case $a in
    0|1|2|3|4|5) input swipe $((W/2)) $(Y 1100) $(r $((W/10)) $((W*9/10))) $(r $((H*20/100)) $((H*45/100))) $(r 150 700);;
    6|7) input swipe $(r $((W/6)) $((W*5/6))) $(Y 900) $(r $((W/6)) $((W*5/6))) $(Y 900) 300;;
    8|9|10|11|12|13|14) i=$((RANDOM % 5)); case $i in 0) x=119;; 1) x=331;; 2) x=523;; 3) x=710;; 4) x=925;; esac
       input tap $(X $x) $(Y 1586); sleep 0.5; j=$((RANDOM % 4)); case $j in 0) x=143;; 1) x=343;; 2) x=543;; 3) x=743;; esac
       input tap $(X $x) $(Y 1765); sleep 0.7; input tap $((W/2)) $((H*8/100));;      # the last tap closes an offer card
    15|16) input tap $(r $((W/6)) $((W*5/6))) $(r $((H*40/100)) $((H*62/100)));;
    17) input swipe $(X 900) $(Y 1765) $(X 200) $(Y 1765) 300;;
    18) input keyevent 4; sleep 0.8; input keyevent 4;;
    19) input tap $(R 992) $(Y 1022);;                      # weather
    20) input tap $(R 992) $(Y 1188);;                      # time of day
    21) input tap $(( 88 * S / 1000 )) $(Y 1188); sleep 1; case $((RANDOM % 5)) in 0) input tap $(X 308) $((H/2 - 88*S/1000));; 1) input tap $(X 772) $((H/2 - 88*S/1000));; 2) input tap $(X 308) $((H/2 + 362*S/1000));; 3) input tap $(X 772) $((H/2 + 362*S/1000));; 4) input tap $(X 747) $((H/2 - 420*S/1000));; esac; sleep 2; input tap $((W/2)) $((H*8/100));;      # another map or a night
    22|23) input tap $(( 88 * S / 1000 )) $(Y 690); sleep 2; input tap $((W/2)) $((H/2 - 100*S/1000)); echo night >> /data/local/tmp/nights.txt; sleep 1;;      # Night Forest: the button, then START
    24|25|26|27|28) input swipe $(r $((W/4)) $((W*3/4))) $(Y $(r 700 1300)) $(X 475) $(Y 1000) 450;;      # whatever lies there goes onto the fire
    29) input swipe $(X 475) $(Y $(r 560 760)) $(r $((W/10)) $((W*9/10))) $(Y 300) 250;;      # a stump at the edge is thrown away
  esac
  sleep 0.8
done
echo "$n actions, nights opened $(grep -c night /data/local/tmp/nights.txt)" > /data/local/tmp/played.txt
