// @ts-check
import { defineConfig } from "astro/config";
import starlight from "@astrojs/starlight";
import { satteri } from "@astrojs/markdown-satteri";
import { baseLinksPlugin } from "./src/base-links.mjs";
import { siteBase, siteOrigin } from "./site.mjs";
import apiSidebar from "./src/generated/api-sidebar.json";

const repo = "https://github.com/hardkoded/nextjs-dotnet-server-actions";

// https://astro.build/config
export default defineConfig({
    site: siteOrigin,
    base: siteBase,
    trailingSlash: "always",
    markdown: {
        processor: satteri({
            mdastPlugins: [baseLinksPlugin()],
        }),
    },
    integrations: [
        starlight({
            title: "Next.js Server Actions for .NET",
            description:
                "Write Next.js Server Actions in C#. A [ServerAction] method becomes a typed 'use server' function that React calls like any Server Action.",
            logo: {
                src: "./src/assets/logo.png",
                alt: "Hardkoded",
            },
            favicon: "/favicon.png",
            customCss: [
                "@fontsource/inter/400.css",
                "@fontsource/inter/500.css",
                "@fontsource/inter/600.css",
                "@fontsource/inter/700.css",
                "@fontsource/dm-mono/400.css",
                "./src/styles/custom.css",
            ],
            expressiveCode: {
                themes: ["github-light", "github-dark"],
                useStarlightDarkModeSwitch: true,
                useStarlightUiThemeColors: true,
            },
            social: [{ icon: "github", label: "GitHub", href: repo }],
            editLink: {
                // Starlight appends the path from docs-site (src/content/docs/...).
                baseUrl: `${repo}/edit/main/docs-site/`,
            },
            credits: false,
            components: {
                Footer: "./src/components/Footer.astro",
                Head: "./src/components/Head.astro",
            },
            sidebar: [
                { label: "Docs", slug: "docs" },
                {
                    label: "Guides",
                    items: [
                        { label: "Quickstart", slug: "quickstart" },
                        { label: "Writing actions", slug: "writing-actions" },
                        { label: "Forms", slug: "forms" },
                        { label: "Errors and validation", slug: "errors" },
                        { label: "Cache, redirects and cookies", slug: "effects" },
                        { label: "Calling from React", slug: "calling-from-react" },
                        { label: "Generated TypeScript", slug: "typescript" },
                        { label: "Security", slug: "security" },
                        { label: "Configuration", slug: "configuration" },
                        { label: "Deploying to Vercel", slug: "deploying-to-vercel" },
                        { label: "Deploying to Azure", slug: "deploying-to-azure" },
                        { label: "Deploying to Azure with azine", slug: "deploying-to-azine" },
                        { label: "Troubleshooting", slug: "troubleshooting" },
                    ],
                },
                {
                    label: "Reference",
                    items: [
                        { label: "Wire protocol", slug: "protocol" },
                        { label: "JavaScript runtime", slug: "runtime" },
                    ],
                },
                {
                    label: "API",
                    collapsed: true,
                    items: apiSidebar,
                },
            ],
        }),
    ],
});
