import type { NextConfig } from 'next'

const config: NextConfig = {
  // The repository root has its own lockfile, which Next.js would take for the root of this app.
  turbopack: { root: import.meta.dirname },
  // For the container image (see the Dockerfile). Other builds, like Vercel's, stay as they are.
  output: process.env.NEXT_OUTPUT === 'standalone' ? 'standalone' : undefined,
}

export default config
