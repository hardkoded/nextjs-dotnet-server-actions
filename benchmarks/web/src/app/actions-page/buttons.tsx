'use client'

import { mixed as dotnetMixed, ping as dotnetPing } from '../../actions-dotnet/bench'
import { nodeMixed, nodePing } from '../../lib/actions'

// The load generator posts to the actions itself. This component only makes Next.js register them.
export function Buttons() {
  return (
    <>
      <button onClick={() => nodePing()}>Node ping</button>
      <button onClick={() => nodeMixed(1)}>Node mixed</button>
      <button onClick={() => dotnetPing()}>.NET ping</button>
      <button onClick={() => dotnetMixed(1)}>.NET mixed</button>
    </>
  )
}
