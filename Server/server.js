const http = require('http');
const { WebSocketServer } = require('ws');

const PORT = process.env.PORT || 8080;
const MATCH_DURATION_SEC = 90;
const MAX_PLAYERS_PER_ROOM = 4;

// Salas activas: codigo -> Room
const rooms = new Map();

const server = http.createServer((req, res) => {
  if (req.url === '/health') {
    res.writeHead(200, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({
      ok: true,
      rooms: rooms.size,
      players: Array.from(rooms.values()).reduce((sum, r) => sum + r.players.size, 0),
    }));
    return;
  }
  res.writeHead(200, { 'Content-Type': 'text/plain; charset=utf-8' });
  res.end('Recolector de Gemas - Servidor Multijugador WebSocket activo.\n');
});

const wss = new WebSocketServer({ server });

function generateRoomCode() {
  const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
  let code = '';
  for (let i = 0; i < 4; i++) {
    code += chars[Math.floor(Math.random() * chars.length)];
  }
  return rooms.has(code) ? generateRoomCode() : code;
}

function send(ws, payload) {
  if (ws.readyState === 1) {
    ws.send(JSON.stringify(payload));
  }
}

function broadcastRoom(room, payload, excludeId = null) {
  const raw = JSON.stringify(payload);
  for (const [pid, player] of room.players.entries()) {
    if (pid !== excludeId && player.ws.readyState === 1) {
      player.ws.send(raw);
    }
  }
}

function serializeRoom(room) {
  const players = [];
  for (const p of room.players.values()) {
    players.push({
      id: p.id,
      name: p.name,
      colorIndex: p.colorIndex,
      score: p.score,
      x: p.x,
      y: p.y,
      moveX: p.moveX,
      moveY: p.moveY,
      lastX: p.lastX,
      lastY: p.lastY,
      isMoving: p.isMoving,
      isHost: p.id === room.hostId,
    });
  }
  return {
    type: 'room_state',
    code: room.code,
    sceneName: room.sceneName,
    started: room.started,
    timeLeft: room.timeLeft,
    hostId: room.hostId,
    players,
    collectedItems: Array.from(room.collectedItems),
  };
}

function startMatchTimer(room) {
  if (room.timer) clearInterval(room.timer);
  room.started = true;
  room.timeLeft = MATCH_DURATION_SEC;
  room.collectedItems.clear();
  for (const p of room.players.values()) {
    p.score = 0;
  }

  broadcastRoom(room, {
    type: 'match_started',
    sceneName: room.sceneName,
    timeLeft: room.timeLeft,
  });

  room.timer = setInterval(() => {
    room.timeLeft -= 1;

    // Cada 15 segundos reaparecen las gemas si ya se recogieron varias
    if (room.timeLeft > 0 && room.timeLeft % 15 === 0 && room.collectedItems.size > 0) {
      room.collectedItems.clear();
      broadcastRoom(room, { type: 'respawn_items' });
    }

    if (room.timeLeft <= 0) {
      clearInterval(room.timer);
      room.timer = null;
      room.started = false;

      const ranking = Array.from(room.players.values())
        .map((p) => ({ id: p.id, name: p.name, score: p.score, colorIndex: p.colorIndex }))
        .sort((a, b) => b.score - a.score);

      broadcastRoom(room, {
        type: 'match_ended',
        ranking,
      });
    } else {
      broadcastRoom(room, {
        type: 'timer_tick',
        timeLeft: room.timeLeft,
      });
    }
  }, 1000);
}

let nextPlayerSeq = 1;

wss.on('connection', (ws) => {
  const playerId = 'P' + nextPlayerSeq++;
  let currentRoom = null;

  send(ws, { type: 'welcome', playerId });

  ws.on('message', (data) => {
    let msg;
    try {
      msg = JSON.parse(data.toString());
    } catch {
      return;
    }

    const type = msg.type;

    if (type === 'create_room' || type === 'quick_match' || type === 'join_room') {
      leaveCurrentRoom();

      const playerName = (msg.name || 'Jugador').toString().trim().slice(0, 16) || 'Jugador';
      const requestedScene = msg.sceneName === 'BosqueNinja' ? 'BosqueNinja' : 'Nivel1';

      let room = null;

      if (type === 'join_room') {
        const code = (msg.code || '').toString().trim().toUpperCase();
        room = rooms.get(code);
        if (!room) {
          send(ws, { type: 'error', message: `La sala "${code}" no existe.` });
          return;
        }
        if (room.players.size >= MAX_PLAYERS_PER_ROOM) {
          send(ws, { type: 'error', message: 'La sala está llena (máximo 4 jugadores).' });
          return;
        }
      } else if (type === 'quick_match') {
        for (const r of rooms.values()) {
          if (r.players.size < MAX_PLAYERS_PER_ROOM && !r.started) {
            room = r;
            break;
          }
        }
      }

      if (!room) {
        const code = generateRoomCode();
        room = {
          code,
          hostId: playerId,
          sceneName: requestedScene,
          started: false,
          timeLeft: MATCH_DURATION_SEC,
          timer: null,
          players: new Map(),
          collectedItems: new Set(),
        };
        rooms.set(code, room);
      }

      const usedColors = new Set(Array.from(room.players.values()).map((p) => p.colorIndex));
      let colorIndex = 0;
      while (usedColors.has(colorIndex) && colorIndex < 4) colorIndex++;

      const player = {
        id: playerId,
        ws,
        name: playerName,
        colorIndex,
        score: 0,
        x: 0,
        y: 0,
        moveX: 0,
        moveY: 0,
        lastX: 0,
        lastY: -1,
        isMoving: false,
      };

      room.players.set(playerId, player);
      currentRoom = room;

      send(ws, {
        ...serializeRoom(room),
        type: 'joined_room',
        playerId,
        colorIndex,
      });

      broadcastRoom(room, serializeRoom(room), playerId);
      return;
    }

    if (!currentRoom) return;
    const self = currentRoom.players.get(playerId);
    if (!self) return;

    if (type === 'set_scene' && currentRoom.hostId === playerId && !currentRoom.started) {
      currentRoom.sceneName = msg.sceneName === 'BosqueNinja' ? 'BosqueNinja' : 'Nivel1';
      broadcastRoom(currentRoom, serializeRoom(currentRoom));
    } else if (type === 'start_match' && currentRoom.hostId === playerId) {
      startMatchTimer(currentRoom);
    } else if (type === 'move') {
      self.x = Number(msg.x) || 0;
      self.y = Number(msg.y) || 0;
      self.moveX = Number(msg.moveX) || 0;
      self.moveY = Number(msg.moveY) || 0;
      self.lastX = Number(msg.lastX) || 0;
      self.lastY = Number(msg.lastY) || -1;
      self.isMoving = Boolean(msg.isMoving);

      broadcastRoom(currentRoom, {
        type: 'player_moved',
        id: playerId,
        x: self.x,
        y: self.y,
        moveX: self.moveX,
        moveY: self.moveY,
        lastX: self.lastX,
        lastY: self.lastY,
        isMoving: self.isMoving,
      }, playerId);
    } else if (type === 'collect_item') {
      const itemId = (msg.itemId || '').toString();
      const delta = Number(msg.delta) || 0;

      if (!itemId || currentRoom.collectedItems.has(itemId)) return;
      currentRoom.collectedItems.add(itemId);
      self.score += delta;

      broadcastRoom(currentRoom, {
        type: 'item_collected',
        itemId,
        playerId,
        delta,
        newScore: self.score,
      });
    } else if (type === 'leave_room') {
      leaveCurrentRoom();
    }
  });

  ws.on('close', () => {
    leaveCurrentRoom();
  });

  function leaveCurrentRoom() {
    if (!currentRoom) return;
    const room = currentRoom;
    currentRoom = null;

    room.players.delete(playerId);
    if (room.players.size === 0) {
      if (room.timer) clearInterval(room.timer);
      rooms.delete(room.code);
      return;
    }

    if (room.hostId === playerId) {
      room.hostId = room.players.keys().next().value;
    }

    broadcastRoom(room, serializeRoom(room));
  }
});

server.listen(PORT, () => {
  console.log(`Servidor Recolector de Gemas escuchando en ws://0.0.0.0:${PORT}`);
});
