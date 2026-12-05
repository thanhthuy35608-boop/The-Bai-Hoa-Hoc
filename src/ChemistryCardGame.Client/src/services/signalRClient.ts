import * as signalR from '@microsoft/signalr';
import type { MatchSnapshotDto, RoomSnapshotDto } from '../types/api';
import { getStoredToken } from './apiClient';

export interface GameHubEventItem {
  eventId: string;
  matchId: string;
  eventType: string;
  summaryVi: string;
  occurredAtUtc: string;
}

class SignalRGameClient {
  private connection: signalR.HubConnection | null = null;
  private startPromise: Promise<void> | null = null;

  async ensureConnected(): Promise<signalR.HubConnection> {
    if (this.connection && this.connection.state === signalR.HubConnectionState.Connected) {
      return this.connection;
    }

    if (!this.connection) {
      this.connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/game', {
          accessTokenFactory: () => getStoredToken() || '',
        })
        .withAutomaticReconnect([0, 1500, 3000, 5000])
        .configureLogging(signalR.LogLevel.Warning)
        .build();
    }

    if (this.connection.state === signalR.HubConnectionState.Disconnected) {
      this.startPromise = this.connection.start().catch((err) => {
        this.startPromise = null;
        throw err;
      });
    }

    if (this.startPromise) {
      await this.startPromise;
    }

    return this.connection;
  }

  async joinRoomChannel(roomCode: string): Promise<void> {
    const conn = await this.ensureConnected();
    await conn.invoke('JoinRoomChannel', roomCode);
  }

  async leaveRoomChannel(roomCode: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke('LeaveRoomChannel', roomCode);
    }
  }

  async joinMatchChannel(matchId: string): Promise<void> {
    const conn = await this.ensureConnected();
    await conn.invoke('JoinMatchChannel', matchId);
  }

  onRoomUpdated(handler: (room: RoomSnapshotDto) => void): () => void {
    void this.ensureConnected().then((conn) => conn.on('RoomUpdated', handler));
    return () => this.connection?.off('RoomUpdated', handler);
  }

  onMatchFound(handler: (payload: { room: RoomSnapshotDto; matchId: string }) => void): () => void {
    void this.ensureConnected().then((conn) => conn.on('MatchFound', handler));
    return () => this.connection?.off('MatchFound', handler);
  }

  onMatchSnapshot(handler: (snapshot: MatchSnapshotDto) => void): () => void {
    void this.ensureConnected().then((conn) => conn.on('MatchSnapshot', handler));
    return () => this.connection?.off('MatchSnapshot', handler);
  }

  onGameEvent(handler: (ev: GameHubEventItem) => void): () => void {
    void this.ensureConnected().then((conn) => conn.on('GameEvent', handler));
    return () => this.connection?.off('GameEvent', handler);
  }

  async disconnect(): Promise<void> {
    if (this.connection) {
      await this.connection.stop();
      this.connection = null;
      this.startPromise = null;
    }
  }
}

export const signalRClient = new SignalRGameClient();
