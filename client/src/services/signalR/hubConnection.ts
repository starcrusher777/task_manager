import * as signalR from '@microsoft/signalr';
import { config } from '@/config';
import { tokenService } from '@/services/auth/tokenService';

let connection: signalR.HubConnection | null = null;

export function getHubConnection(): signalR.HubConnection | null {
  return connection;
}

export function createHubConnection(): signalR.HubConnection {
  if (connection) return connection;
  const token = tokenService.getToken();
  connection = new signalR.HubConnectionBuilder()
    .withUrl(config.signalRUrl, {
      accessTokenFactory: () => Promise.resolve(token || ''),
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000])
    .configureLogging(signalR.LogLevel.Information)
    .build();
  return connection;
}

export function stopHubConnection(): void {
  if (connection) {
    connection.stop();
    connection = null;
  }
}
