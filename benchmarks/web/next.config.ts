import type { NextConfig } from 'next'

const config: NextConfig = {
  // Morph needs the experimental Go routes of Next.js.
  experimental: { goRoutes: true },
  turbopack: { root: import.meta.dirname },
}

export default config
