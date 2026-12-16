#!/usr/bin/env bash
# Downloads the MongoDB image before a job needs it. Docker Hub limits downloads from GitHub's shared addresses, so this
# falls back to Google's mirror of Docker Hub, and tries again for a few minutes.
set -u

image=mongo:8.0
mirror=mirror.gcr.io/library/$image

for delay in 10 30 60 120 0; do
  if docker pull --quiet "$image"; then
    exit 0
  fi
  if docker pull --quiet "$mirror" && docker tag "$mirror" "$image"; then
    exit 0
  fi
  echo "Could not download $image. Waiting $delay seconds."
  sleep "$delay"
done

echo "::error::Could not download $image from Docker Hub or its mirror."
exit 1
