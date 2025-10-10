#!/bin/bash

cd web-client

case $1 in
  --install)
  npm install
  ;;
  --build)
  npm run build
  ;;
  --preview)
  npm run preview
  ;;
  *)
  npm run dev
esac
