import type { Metadata } from 'next'
import './globals.css'

export const metadata: Metadata = {
  title: 'Todos · Server Actions in .NET',
  description: 'A Next.js app whose Server Actions are C# methods.',
}

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <body>
        <main>{children}</main>
        <footer>
          Every mutation on this page is a C# method, called as a Next.js Server Action.
        </footer>
      </body>
    </html>
  )
}
