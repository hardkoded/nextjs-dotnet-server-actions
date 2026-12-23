'use server'

import { mixed, ping } from './work'

export async function nodePing() {
  return ping()
}

export async function nodeMixed(id: number) {
  return mixed(id)
}
