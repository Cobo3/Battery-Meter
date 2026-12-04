#!/bin/zsh
# Builds "Battery Meter.app" for macOS: a self-contained menu bar app (no Dock icon) that runs without
# installing .NET. Run from anywhere: tools/make-mac-app.sh [--install] [--zip] [--rid osx-arm64|osx-x64]
#   --install  also copies the app to /Applications, replacing the copy there (quit it first).
#   --zip      also zips it as BatteryMeter-mac-arm64.zip (or -x64), the file a release carries for auto-update.
# The app is ad-hoc signed, not notarized: on another Mac, the first launch needs right-click > Open.
set -euo pipefail

root=${0:A:h:h}
rid=osx-arm64
install=false
zip=false
while (( $# )); do
    case $1 in
        --install) install=true ;;
        --zip) zip=true ;;
        --rid) rid=$2; shift ;;
        *) echo "Unknown option: $1" >&2; exit 2 ;;
    esac
    shift
done

project=$root/src/BatteryMeter.Mac/BatteryMeter.Mac.csproj
out=$root/artifacts/mac
publish=$out/publish-$rid
app="$out/Battery Meter.app"
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' $root/Directory.Build.props)
bundleId=$(sed -n 's:.*<BundleIdentifier>\(.*\)</BundleIdentifier>.*:\1:p' $project)

rm -rf $publish $app
dotnet publish $project -c Release -r $rid --self-contained -p:UseAppHost=true -o $publish

mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
cp -R $publish/. "$app/Contents/MacOS/"

# The icon: the Windows app's 256-pixel battery, at the sizes an .icns holds.
iconset=$(mktemp -d)/AppIcon.iconset
mkdir -p $iconset
sips -s format png $root/src/BatteryMeter/app.ico --out $iconset/base.png >/dev/null
for size in 16 32 128 256; do
    sips -z $size $size $iconset/base.png --out $iconset/icon_${size}x${size}.png >/dev/null
    sips -z $((size * 2)) $((size * 2)) $iconset/base.png --out $iconset/icon_${size}x${size}@2x.png >/dev/null
done
rm $iconset/base.png
iconutil -c icns $iconset -o "$app/Contents/Resources/AppIcon.icns"

cat > "$app/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>Battery Meter</string>
    <key>CFBundleDisplayName</key>
    <string>Battery Meter</string>
    <key>CFBundleIdentifier</key>
    <string>$bundleId</string>
    <key>CFBundleExecutable</key>
    <string>BatteryMeter</string>
    <key>CFBundleIconFile</key>
    <string>AppIcon</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>$version</string>
    <key>CFBundleVersion</key>
    <string>$version</string>
    <key>LSMinimumSystemVersion</key>
    <string>13.0</string>
    <key>LSUIElement</key>
    <true/>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
PLIST

codesign --force --deep --sign - "$app"
echo "Built $app ($version, $rid)"

if $install; then
    rm -rf "/Applications/Battery Meter.app"
    cp -R "$app" /Applications/
    echo "Installed /Applications/Battery Meter.app"
fi

if $zip; then
    archive=$out/BatteryMeter-mac-${rid#osx-}.zip
    rm -f $archive
    ditto -c -k --keepParent "$app" $archive # ditto, not zip: keeps the bundle's symlinks and signature.
    echo "Zipped $archive"
fi
