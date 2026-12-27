# Code Signing with SignPath Foundation (Free for Open Source)

FitnessHome ships hardened **Inno Setup 6.7.3 (`.exe`)** installers (`SolidCompression=no`, non-solid `zip/9`, complete PE `VersionInfo*` metadata, least-privilege UAC, zero shell droppers) to minimize Windows Defender false positives. To also eliminate Windows SmartScreen's *"Unknown publisher"* prompt, [`.github/workflows/release.yml`](../.github/workflows/release.yml) includes a turnkey **SignPath Foundation** signing job that activates automatically once your project is enrolled.

## 1. Enroll with SignPath Foundation

1. Apply at [https://signpath.org/projects/](https://signpath.org/projects/) (FitnessHome qualifies as a public, MIT-licensed open-source project built exclusively on GitHub-hosted runners).
2. Once approved, create a SignPath project (e.g., slug `fitnesshome`) and a signing policy (e.g., slug `release-signing`).

## 2. Configure the SignPath Artifact Configuration

In SignPath, create an Artifact Configuration matching the `unsigned-installers` GitHub Actions artifact uploaded by `release.yml`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<artifact-configuration xmlns="http://signpath.io/artifact-configuration/v1">
  <zip-file>
    <pe-file path="FitnessHome-Demo-Setup-win-x64.exe" />
    <pe-file path="FitnessHome-Production-Setup-win-x64.exe" />
  </zip-file>
</artifact-configuration>
```

> **Note:** `packaging/inno/FitnessHome.iss` sets `SignedUninstaller=no` so SignPath signs the compiled outer setup PE executables cleanly without mismatched embedded uninstaller expectations.

## 3. Add GitHub Actions Secrets & Variables

In **GitHub → Settings → Secrets and variables → Actions**:

- **Secret:**
  - `SIGNPATH_API_TOKEN` — API token from your SignPath user profile
- **Variables:**
  - `SIGNPATH_ORGANIZATION_ID` — your SignPath organization GUID
  - `SIGNPATH_PROJECT_SLUG` — *(optional, defaults to `fitnesshome`)*
  - `SIGNPATH_SIGNING_POLICY_SLUG` — *(optional, defaults to `release-signing`)*

## How `release.yml` Handles Signing

- **Before enrollment (`SIGNPATH_ORGANIZATION_ID` not set):** The `sign` job is skipped cleanly and `publish-release` publishes the unsigned `.exe` installers, portable `.zip`, and `SHA256SUMS.txt`.
- **After enrollment:** The `sign` job submits the `unsigned-installers` artifact from the GitHub-hosted `windows-latest` build job to SignPath, waits for completion, and passes the signed `.exe` files to `publish-release`, which computes `SHA256SUMS.txt` over the **final signed** binaries before publishing the GitHub Release.

## Reporting False Positives While Unsigned

If Microsoft Defender ever flags a new unsigned release executable:

1. Open the [Microsoft Security Intelligence File Submission Portal](https://www.microsoft.com/en-us/wdsi/filesubmission).
2. Choose **Software developer**, upload the installer `.exe`, and state that it is an Inno Setup 6.7.3 installer for the open-source MIT-licensed FitnessHome desktop application.
3. Microsoft typically updates definitions within hours.
