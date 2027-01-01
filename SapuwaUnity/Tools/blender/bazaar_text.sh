#!/bin/bash
# Writes the Hindi signs of the bazaar as pictures. ffmpeg with libass, because Devanagari letters join.   bazaar_text.sh <folder>
sign() { # name width height ground edge ink(BBGGRR) size text
  cat > "$D/$1.ass" <<A
[Script Info]
ScriptType: v4.00+
PlayResX: $2
PlayResY: $3
[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, OutlineColour, BackColour, Bold, Italic, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV
Style: S,Noto Sans Devanagari,$7,&H00$6,&H00$6,&H00000000,-1,0,1,0,0,5,0,0,0
[Events]
Format: Layer, Start, End, Style, Text
Dialogue: 0,0:00:00.00,0:00:09.00,S,$8
A
  local m=$(($3 * 7 / 100)) t=$(($3 * 35 / 1000))
  ffmpeg -v error -y -f lavfi -i "color=c=$4:s=$2x$3:d=1" -vf "drawbox=x=$m:y=$m:w=iw-2*$m:h=ih-2*$m:color=$5:t=$t,ass=$D/$1.ass" -frames:v 1 "$D/$1.png"
}
D=$1
sign banner 1024 256 0xB81F1A 0xFFCC4D 59DBFF 170 "गाँव का हाट"
sign udhaar 512 256 0xEDE0BD 0xA61A14 141AA6 96 "उधार बंद है"
sign gaadi 512 256 0xF2C740 0x1F1A17 171A1F 90 "गाड़ी मना है"
