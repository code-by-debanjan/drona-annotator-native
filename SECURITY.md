# Security Policy

Drona Annotator draws on top of the screen, can capture the screen for screenshots, and reads and writes local files. Security and privacy reports are welcome.

## Supported versions and platforms

Only the latest release receives security fixes. Please reproduce a problem on the latest release before reporting it.

| Version        | Supported |
| -------------- | --------- |
| Latest release | Yes       |
| Older releases | No        |

Supported platform: Windows 10 version 2004 (build 19041) or later, and Windows 11, on x64. A macOS app is planned but not released.

## Reporting a vulnerability

Please **do not open a public issue** for a security problem. Use either channel:

1. **GitHub private vulnerability reporting** (preferred): open the repository's **Security** tab and choose **Report a vulnerability**, or go to <https://github.com/code-by-debanjan/drona-annotator-native/security/advisories/new>.
2. **Email** (if GitHub is unavailable or you have no GitHub account): <debanjanbhattacharyaa@gmail.com>, with the subject "Drona Annotator security".

Include:

- The version of the app and the Windows build.
- What you did, what you expected and what happened.
- A minimal sample file if it is a file-parsing problem (for example an image or SVG).
- The impact you think it has.

## Response times

- We aim to **acknowledge** a report within **7 days**.
- We aim to release a **fix or mitigation within 90 days** of confirming the issue. Please keep the details private until then.
- Confirmed issues are published as a **GitHub Security Advisory**, with a **CVE** where applicable, and the reporter is credited unless they prefer to stay anonymous.

## Safe harbor

Good-faith research that follows this policy, avoids privacy violations and data destruction, and gives us time to fix the issue will not be pursued legally.

## What is in scope

- Any network request the app makes (it is designed to make none).
- Screen content, screenshots or marks leaving the machine, or being written to disk without a user action.
- Reading the clipboard (the app only writes an image to it when you press **Copy screenshot**).
- Unsafe handling of picture files added to a whiteboard: path or network access from an SVG, code execution, and crashes or resource exhaustion (memory or processor) triggered by a crafted file.
- Problems in settings, diagnostics or log files that expose private data (display names, file contents, exception details).
- Problems in the installers or release files, for example a file that is not what the release says it is.
- Vulnerable or banned third-party packages.

## Out of scope

- Findings that need an already-compromised machine or administrator access.
- Protected (DRM) video appearing black. This is an operating-system limit.
- Marks and the toolbar not being visible to viewers of a screen share while **Live background** is on. This is a documented limit (see [docs/PARITY.md](docs/PARITY.md)).
- Slowness from ordinary heavy use, such as a very large number of marks drawn on one machine. (Resource exhaustion caused by a crafted file is in scope.)
- Missing code signing on the MSI and EXE installers. This is a known gap and signing is planned. Windows may warn about an unknown publisher until it is in place; use the checksums below in the meantime.
- Issues in unreleased macOS work.

## How the app is designed

These design rules are what a report is measured against:

- **No network.** The app does not use the network, has no telemetry or crash reporting, and does not update itself. This can be checked: the Store package (MSIX) declares no network capability, and the continuous-integration build fails if the project references a telemetry, crash-reporting or auto-update package. The MSI and EXE installers cannot be sandboxed that way, so for them the claim rests on that package check and on the open source code.
- **Local only.** Screen images, marks and whiteboards live in memory. A PNG is written only when you press **Save screenshot**, and an image is placed on the clipboard only when you press **Copy screenshot**.
- **No clipboard reading, paste or drag-and-drop.** Pictures are only opened from files you choose in the file dialog.
- **Untrusted pictures.** An SVG is scanned before it is rendered. These are rejected: a DOCTYPE, scripts, `foreignObject`, event attributes, any `href` (including on `<use>` and `<image>`) that is not an internal `#id` or an embedded image, and CSS that reaches outside the file (`@import` or `url()` in a `<style>` element or a `style` attribute). Picture files larger than 25 MB are refused.
- **Diagnostics stay local.** The log keeps metadata only, with no free-form messages, display names or exception text in an export.
- **Settings are small.** `settings.json` holds preferences only; it never holds marks, screen content or credentials.

## Getting and verifying the app

Official channels:

- This repository's **Releases** page.
- The **Microsoft Store**, once the app is listed there. The Store package is signed by Microsoft. This policy will name the listing when it exists.

Do not run installers shared from other places. Releases are built by a GitHub Actions workflow from this repository. Release and Store credentials are never committed to the repository.

Each release includes `SHA256SUMS.txt`. To check a file in PowerShell:

```powershell
Get-FileHash .\Drona_Annotator_<version>.msi -Algorithm SHA256
```

Compare the result with the line for that file in `SHA256SUMS.txt`.

Each release is also built with build provenance. With the [GitHub CLI](https://cli.github.com/), you can prove a file came from this repository's workflow:

```powershell
gh attestation verify .\Drona_Annotator_<version>.exe --repo code-by-debanjan/drona-annotator-native
```
