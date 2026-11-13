# macOS GitHub package

This creates a local universal ZIP without Developer ID signing or notarization. The linker may embed an ad-hoc signature; that is not a trusted distribution signature. It does not publish a release or enable CI. It requires Xcode and writes only to a new output directory whose parent already exists:

```sh
macos/scripts/package-unsigned.sh /absolute/path/to/new-output-directory
```

The directory contains `DronaAnnotator-unsigned.zip` and the retained Xcode `DerivedData`. Existing output paths are rejected; a failed build may leave a partial output directory for inspection. The ZIP contains `DronaAnnotator.app` and supports Apple Silicon and Intel.

This is not a release-ready package. Gatekeeper may block or warn about it; signing and notarization are undecided. Before distributing, resolve those decisions and complete the [macOS release checklist](../../docs/qa/checklist-macos.md), including clean-machine and offline installation tests. Removing the app does not remove its settings or logs in `~/Library/Application Support/DronaAnnotator`.

The launch-at-login option uses `SMAppService`, which Apple documents as requiring a code-signed app. Login registration and behavior of this local build have not been verified.
