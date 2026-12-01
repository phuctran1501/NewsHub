import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
  type HubConnection,
} from '@microsoft/signalr'
import { useEffect, useMemo, useState } from 'react'
import { env } from '@/config/env'
import { getAccessToken, onTokenChange } from '@/services/tokenStore'

interface UseSignalROptions {
  enabled?: boolean
  hubPath?: string
}

const RECONNECT_DELAYS_MS = [0, 2000, 5000, 10000, 30000]

export function useSignalR(options: UseSignalROptions = {}) {
  const { enabled = false, hubPath = '/hubs/notifications' } = options
  const [connectionState, setConnectionState] = useState<HubConnectionState>(
    HubConnectionState.Disconnected,
  )
  const [tokenVersion, setTokenVersion] = useState(0)

  useEffect(() => {
    return onTokenChange(() => {
      setTokenVersion((prev) => prev + 1)
    })
  }, [])

  const connection = useMemo<HubConnection | null>(() => {
    if (!enabled) {
      return null
    }

    // tokenVersion forces a fresh HubConnection when JWT changes (login/logout/refresh)
    void tokenVersion

    return new HubConnectionBuilder()
      .withUrl(`${env.apiBaseUrl}${hubPath}`, {
        accessTokenFactory: () => getAccessToken() ?? '',
      })
      .withAutomaticReconnect(RECONNECT_DELAYS_MS)
      .configureLogging(env.isDevelopment ? LogLevel.Warning : LogLevel.Error)
      .build()
  }, [enabled, hubPath, tokenVersion])

  useEffect(() => {
    if (!connection) {
      return
    }

    let isDisposed = false

    connection.onreconnecting(() => {
      if (!isDisposed) setConnectionState(HubConnectionState.Reconnecting)
    })
    connection.onreconnected(() => {
      if (!isDisposed) setConnectionState(HubConnectionState.Connected)
    })
    connection.onclose(() => {
      if (!isDisposed) setConnectionState(HubConnectionState.Disconnected)
    })

    const startTimer = window.setTimeout(() => {
      if (isDisposed) return
      setConnectionState(HubConnectionState.Connecting)
      connection
        .start()
        .then(() => {
          if (!isDisposed) setConnectionState(HubConnectionState.Connected)
        })
        .catch(() => {
          if (!isDisposed) setConnectionState(HubConnectionState.Disconnected)
        })
    }, 250)

    return () => {
      isDisposed = true
      window.clearTimeout(startTimer)
      void connection.stop().catch(() => {
        // Ignore teardown errors when connection was mid-negotiation
      })
    }
  }, [connection])

  const effectiveState = connection ? connectionState : HubConnectionState.Disconnected

  return {
    connection,
    connectionState: effectiveState,
    isConnected: effectiveState === HubConnectionState.Connected,
  }
}
