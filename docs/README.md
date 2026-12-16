# FitnessHome documentation site

This folder contains the **Astro + Starlight** documentation site and custom scroll-driven landing page for FitnessHome, deployed automatically to GitHub Pages (`https://fitnesshome.nethmina.me/`) by `.github/workflows/docs.yml`.

## Run locally

```powershell
npm --prefix docs ci
npm --prefix docs run dev
```

Open `http://localhost:4321/` to preview the landing page and Starlight documentation.

## Build for production

```powershell
npm --prefix docs run build
```

## Optional local pre-push check

Install the validation-only git hook to verify `docs/` builds before pushing:

```powershell
.\scripts\install-hooks.ps1
```

## Structure

- `docs/src/pages/index.astro`: Custom scroll-driven landing page with a preloading splash screen (`LandingSplash.astro` and `landingLoader.ts`), 3D MacBook hero, live Mifflin-St Jeor calculator, and frosted-glass navbar.
- `docs/src/content/docs/guides/`: Setup, demo accounts (`FitnessHome Admin`, `FitnessHome Trainer`, `FitnessHome Member`), and Visual Studio WinForms Designer guide.
- `docs/src/content/docs/features/`: Feature-by-feature guides for Onboarding, Member, Trainer, and Administrator portals with live desktop screenshots.
- `docs/src/content/docs/architecture/`: System architecture, 16-table Mermaid ERD, and Argon2id/DPAPI security model.
- `docs/src/content/docs/runbooks/`: Production deployment, verified nightly backups, and headless CLI reference.
