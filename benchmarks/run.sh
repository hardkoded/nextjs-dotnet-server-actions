#!/usr/bin/env bash
# Builds the benchmark image from this checkout and runs it.
#
#   benchmarks/run.sh --check            only verify that all implementations answer the same
#   benchmarks/run.sh                    measure, then write the results and the docs page
#
# Other options are passed to run.mjs (see README.md). BENCH_PACKAGES=x.y.z measures the published
# NuGet and npm packages of that version instead of this checkout. BENCH_IMAGE runs an image that
# is already built.
set -euo pipefail
cd "$(dirname "$0")/.."

image=${BENCH_IMAGE:-}
if [[ -z "$image" ]]; then
  image=nextjs-dotnet-benchmarks
  docker build -f benchmarks/Dockerfile --build-arg PACKAGES="${BENCH_PACKAGES:-}" -t "$image" .
fi

commit=$(git rev-parse HEAD)
# The outputs of a run do not count.
dirty=$([[ -z "$(git status --porcelain -- . ':!benchmarks/results' ':!docs-site')" ]] && echo false || echo true)
# Kept after the run, to copy the results out of it.
container=$(docker create --init --shm-size=512m \
  -e BENCH_COMMIT="$commit" -e BENCH_DIRTY="$dirty" -e BENCH_PACKAGES="${BENCH_PACKAGES:-}" \
  "$image" "$@")
trap 'docker rm -fv "$container" >/dev/null' EXIT
trap 'exit 1' INT TERM HUP

status=0
docker start -a "$container" || status=$?

for argument in "$@"; do
  [[ $argument == --check ]] && exit "$status"
done

# A run that failed still leaves the trials that completed.
mkdir -p benchmarks/results
docker cp "$container:/work/benchmarks/results/results.json" benchmarks/results/results.json
[[ $status -eq 0 ]] || exit "$status"
docker run --rm -u "$(id -u):$(id -g)" -v "$PWD:/repo" -w /repo --entrypoint node "$image" benchmarks/report.mjs
