#!/bin/bash
# Writes the Hindi signs of the fair as pictures, in the way of bazaar_text.sh.   mela_text.sh <folder>
H=$(cd "$(dirname "$0")" && pwd); D=$1
source <(sed -n '/^sign() {/,/^}/p' "$H/bazaar_text.sh")
sign mela 1024 256 0x8C1446 0xFFCC4D 59DBFF 170 "गाँव का मेला"
sign chanda 256 128 0xEDE0BD 0xA61A14 141AA6 84 "चंदा"
sign laddoo 256 128 0xC2185B 0xFFD54F 59DBFF 76 "लड्डू"
sign amma 512 128 0x145A4A 0xFFCC4D 59DBFF 74 "सरपंच अम्मा"
