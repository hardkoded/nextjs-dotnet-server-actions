# Next.js Server Actions for .NET docs

The documentation site is [Astro Starlight](https://starlight.astro.build/). The published site is [https://www.hardkoded.com/nextjs-dotnet-server-actions/](https://www.hardkoded.com/nextjs-dotnet-server-actions/).

## Preview locally

From this directory:

```bash
npm ci
npm run dev
```

Open http://localhost:4321/nextjs-dotnet-server-actions/ . The path includes `/nextjs-dotnet-server-actions/` because that is the base path on hardkoded.com.

The site root is a marketing page (`src/pages/index.astro`), not the Starlight home. Documentation starts at `/docs/`. The guides are Markdown files in `src/content/docs/`, edited by hand. Root-relative links in them (`/forms/`) get the base path added by `src/base-links.mjs`.

Search is built with the production output:

```bash
npm run build
npm run preview
```

## Regenerate the API reference

The pages under `src/content/docs/api/` are generated. They are not edited by hand.

```bash
npm run api
```

That needs the .NET 10 SDK. It restores the local DocFX tool (`dotnet-tools.json`, DocFX 2.80.1), runs `docfx metadata` on `src/NextDotnet.ServerActions` (`net10.0`), and writes Markdown into `src/content/docs/api/`. Commit the generated pages and `src/generated/api-sidebar.json`.

`npm run api -- --skip-metadata` rebuilds the Markdown from `docs-site/.api-yaml` without running DocFX again.

The npm runtime has no generated reference. `src/content/docs/runtime.md` describes its exports by hand.

## Hosting

Vercel hosts the site, as the `nextjs-dotnet-server-actions` project with `docs-site` as its root directory. The Vercel Git integration publishes it on push to `main`. `vercel.json` in this folder serves the build under `/nextjs-dotnet-server-actions/`, and hardkoded.com rewrites that path to this project.

`.github/workflows/docs.yml` builds the site on every pull request and push to `main`, and checks that the API reference is up to date. It does not deploy.

## Colors

Fuchsia on plum-black, distinct from the other Hardkoded sites.

| | Dark | Light |
| --- | --- | --- |
| Background | `#110812` | `#ffffff` |
| Accent | `#e879f9` (landing), `#d946ef` (docs) | `#a21caf` |
| Accent deep | `#c026d3` | `#4a044e` |
| Accent low | `#3b0f45` | `#fae8ff` |
