#!/usr/bin/env bash
#
# Builds the release APK of HardCopy Recover, the Android recovery app, signed with the release key (or,
# with --debug-key, with the SDK's debug key), after wiping the working tree back to what git tracks. The
# result is one file:
#
#   artifacts/Enigma.HardCopy.Recover-X.Y.Z.apk             signed with the release key
#   artifacts/Enigma.HardCopy.Recover-X.Y.Z-debug-key.apk   with --debug-key
#
# X.Y.Z is the <Version> in Directory.Build.props.
#
# Why the clean: a signing that fails leaves an unsigned "-Signed.apk" behind, which the next build takes
# as up to date, and `dotnet clean` does not remove the publish folder. `git clean -dxf` deletes every
# ignored and untracked file (bin/, obj/, .vs/, TestResults/, ...), so the release is built from the
# sources alone. Keystores (*.keystore, *.jks) are never deleted, and artifacts/ is kept, but for the APK
# about to be built. Untracked files that are not ignored may be work in progress: the script lists them
# and stops, unless --force is given.
#
# Why the release key: Android only accepts an update signed with the key the installed app was signed
# with, so every release is signed with the one release key (docs/android.md, "Create the release key"),
# never with the SDK's debug key. Without the keystore the script stops before anything is deleted.
#
# --debug-key signs with the SDK's debug key instead, as a plain `dotnet build -c Release` does: no
# keystore and no password, and the HARDCOPY_ANDROID_* variables are ignored. That APK is for your own
# phone, never for a release. The debug key is this machine's own, created by the SDK on first use
# (~/.local/share/Xamarin/Mono for Android/debug.keystore): only a build signed with it can update an
# app installed from one. The app stores nothing, so uninstalling it first is the way out.
#
# Usage:
#   packaging/android/android-signed-apk.sh [--force] [--debug-key]
#
#   --force      also delete the untracked files that are not ignored
#   --debug-key  sign with the SDK's debug key: no keystore, no password; never for a release
#   -h, --help   print this help
#
# Environment:
#   HARDCOPY_ANDROID_KEYSTORE           the release keystore
#                                       (default: $HOME/keystores/hardcopy-recover.keystore)
#   HARDCOPY_ANDROID_KEY_ALIAS          the key's alias in it (default: hardcopy-recover)
#   HARDCOPY_ANDROID_KEYSTORE_PASSWORD  its password, which is also the key's; asked for, without echo,
#                                       when unset
#
# Requires git, the .NET SDK pinned in global.json, the .NET android workload, an Android SDK and a JDK
# (docs/android.md, "Prerequisites"). Close the IDEs that have the repository open first.

set -euo pipefail

readonly DEFAULT_KEYSTORE="$HOME/keystores/hardcopy-recover.keystore"
readonly DEFAULT_KEY_ALIAS=hardcopy-recover

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd -- "$SCRIPT_DIR/../.." && pwd)"
readonly SCRIPT_DIR ROOT
readonly PROJECT_DIR="$ROOT/src/Enigma.HardCopy.Recover.Android"
readonly PUBLISH_DIR="$PROJECT_DIR/bin/Release/net10.0-android/publish"
readonly ARTIFACTS="$ROOT/artifacts"

usage() {
    # The header comment is the help: print it without its leading "# ".
    sed -n '2,/^[^#]/s/^# \{0,1\}//p' "${BASH_SOURCE[0]}"
}

fail() {
    echo "error: $*" >&2
    exit 1
}

force=false
debug_key=false
while [[ $# -gt 0 ]]; do
    case "$1" in
        --force) force=true ;;
        --debug-key) debug_key=true ;;
        -h | --help) usage; exit 0 ;;
        *)
            echo "error: unknown argument '$1'" >&2
            echo >&2
            usage >&2
            exit 2
            ;;
    esac
    shift
done

# Everything is checked before anything is deleted: a refusal leaves the tree as it was.

command -v git >/dev/null 2>&1 || fail "git is not on PATH."
command -v dotnet >/dev/null 2>&1 || fail "dotnet is not on PATH."

# git clean must wipe this repository from its root: not a parent repository, not a copy without .git.
prefix="$(git -C "$ROOT" rev-parse --show-prefix 2>/dev/null)" || fail "$ROOT is not a git work tree."
[[ -z "$prefix" ]] || fail "$ROOT is not the root of its git work tree."

version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$ROOT/Directory.Build.props")"
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "Directory.Build.props has no <Version> of the form X.Y.Z."

# The debug key's APK has a name of its own: it must neither pass for a release nor replace one.
suffix=""
[[ "$debug_key" != true ]] || suffix="-debug-key"
apk="$ARTIFACTS/Enigma.HardCopy.Recover-$version$suffix.apk"

if [[ "$debug_key" != true ]]; then
    keystore="${HARDCOPY_ANDROID_KEYSTORE:-$DEFAULT_KEYSTORE}"
    key_alias="${HARDCOPY_ANDROID_KEY_ALIAS:-$DEFAULT_KEY_ALIAS}"

    if [[ ! -f "$keystore" ]]; then
        cat >&2 <<EOF
error: no release keystore at '$keystore', so nothing was deleted or built.
Set HARDCOPY_ANDROID_KEYSTORE to the keystore (and HARDCOPY_ANDROID_KEY_ALIAS if its alias is not
"$DEFAULT_KEY_ALIAS"). Creating the key is a one-time step: docs/android.md,
"Create the release key".
For your own phone, --debug-key signs with the SDK's debug key instead, with no keystore.
EOF
        exit 1
    fi

    # MSBuild would resolve a relative path against the project directory, not against the caller's.
    keystore="$(cd -- "$(dirname -- "$keystore")" && pwd)/$(basename -- "$keystore")"
fi

untracked="$(git -C "$ROOT" ls-files --others --exclude-standard)"
if [[ -n "$untracked" && "$force" != true ]]; then
    {
        echo "error: these untracked files are not ignored, and git clean would delete them:"
        printf '%s\n' "$untracked" | sed 's/^/    /'
        echo "Commit, stash or move them, or re-run with --force to delete them."
    } >&2
    exit 1
fi

signing=()
if [[ "$debug_key" != true ]]; then
    if [[ -z "${HARDCOPY_ANDROID_KEYSTORE_PASSWORD:-}" ]]; then
        [[ -t 0 ]] || fail "HARDCOPY_ANDROID_KEYSTORE_PASSWORD is not set, and there is no terminal to ask for it."
        read -rsp "Keystore password: " HARDCOPY_ANDROID_KEYSTORE_PASSWORD
        echo
        [[ -n "$HARDCOPY_ANDROID_KEYSTORE_PASSWORD" ]] || fail "the keystore password is empty."
    fi

    # The Android build reads the password from the environment (the env: references below), so it
    # appears neither on a command line, nor in the process list, nor in the build log. It goes with
    # this process.
    export HARDCOPY_ANDROID_KEYSTORE_PASSWORD

    # Without these properties the Android build signs with the SDK's debug key.
    signing=(
        -p:AndroidKeyStore=true
        -p:AndroidSigningKeyStore="$keystore"
        -p:AndroidSigningKeyAlias="$key_alias"
        -p:AndroidSigningStorePass=env:HARDCOPY_ANDROID_KEYSTORE_PASSWORD
        -p:AndroidSigningKeyPass=env:HARDCOPY_ANDROID_KEYSTORE_PASSWORD
    )
    what="signed release APK"
else
    what="APK signed with the SDK's debug key"
fi

# dotnet picks its SDK from the global.json above the current directory, not above the project: from
# anywhere else, the SDK pinned in global.json would be ignored.
cd -- "$ROOT"

echo "HardCopy Recover $version: $what"
echo

# Build servers left running by earlier builds can hold files under bin/ and obj/, which git clean then
# cannot delete. They start again on demand.
echo "==> Stopping the .NET build servers"
dotnet build-server shutdown >/dev/null || echo "warning: could not stop the .NET build servers." >&2

echo "==> Cleaning the working tree (git clean -dxf, keystores and artifacts/ kept)"
git -C "$ROOT" clean -dxf -e '*.keystore' -e '*.jks' -e '/artifacts/'
# An earlier build of the same version goes, or it would pass for this one if this one fails.
rm -f -- "$apk"

echo "==> Publishing the $what"
# ${signing[@]+...}: bash before 4.4 calls an empty array unbound under set -u.
# AndroidPackageFormat: a Release build makes an .aab as well unless told that the .apk is enough.
if ! dotnet publish "$PROJECT_DIR/Enigma.HardCopy.Recover.Android.csproj" -c Release -f net10.0-android \
    -p:AndroidPackageFormat=apk ${signing[@]+"${signing[@]}"}; then
    fail "dotnet publish failed. A signing failure shows only as MSB6006 (\"java\" exited with code 2): see docs/android.md, \"Troubleshooting\"."
fi

# The build leaves the unsigned package beside the signed one; only the signed one can be installed.
shopt -s nullglob
signed=("$PUBLISH_DIR"/*-Signed.apk)
shopt -u nullglob
[[ ${#signed[@]} -eq 1 ]] || fail "expected exactly one *-Signed.apk in $PUBLISH_DIR, found ${#signed[@]}."

mkdir -p -- "$ARTIFACTS"
cp -- "${signed[0]}" "$apk"

echo
echo "    $apk ($(du -h -- "$apk" | cut -f1))"
echo
if [[ "$debug_key" == true ]]; then
    echo "Done. Signed with the SDK's debug key: for your own phone, never for a release. To install it:"
    echo "    adb install -r \"$apk\""
else
    echo "Done. Check the signature before it goes anywhere (docs/android.md, \"Check it before publishing\"):"
    echo "    apksigner verify --verbose --print-certs \"$apk\""
fi
