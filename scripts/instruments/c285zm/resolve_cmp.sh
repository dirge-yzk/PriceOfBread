#!/bin/bash
# 使い捨ての写し：measure.sh の :58〜65 の解き方を取り出し、解いた dotnet を echo する。$1=measure.sh の道 $2=出力の先頭に付けない
f="$1"
body=$(awk '/^DOTNET="\$\{DOTNET:-\}"/{p=1} p{print} /^\[ -n "\$DOTNET" \] && \[ -x/{exit}' "$f" | grep -v '^\[ -n "\$DOTNET" \] && \[ -x')
eval "$body"
echo "resolved=$DOTNET"
