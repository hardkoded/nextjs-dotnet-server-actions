import type { NextConfig } from 'next'

const config: NextConfig = {
  // The repository root has its own lockfile, which Next.js would take for the root of this app.
  turbopack: { root: import.meta.dirname },
}

export default config
