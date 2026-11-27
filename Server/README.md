# Servidor Multijugador - Recolector de Gemas

Servidor WebSocket en Node.js para partidas multijugador en tiempo real (hasta 4 jugadores por sala, sincronización de posición, animaciones, gemas, trampas, temporizador de 90 segundos y marcador en vivo).

## Opción 1: Probar en tu PC (Local / Red Local Wi-Fi)

1. Abre una terminal en la carpeta `Server/`:
   ```bash
   cd Server
   npm install
   npm start
   ```
2. Verás el mensaje: `Servidor Recolector de Gemas escuchando en ws://0.0.0.0:8080`.
3. En el juego (Menú Principal -> **MULTIJUGADOR**):
   - En tu misma PC usa: `ws://localhost:8080`
   - Si otro compañero juega desde otra PC o celular en tu mismo Wi-Fi, usa la IP local de tu PC, por ejemplo: `ws://192.168.1.50:8080`

## Opción 2: Subirlo a Internet GRATIS (Render.com) para jugar desde cualquier lugar / itch.io

1. Sube la carpeta `Server/` a un repositorio de **GitHub** (puede ser el mismo repo del proyecto).
2. Entra a [render.com](https://render.com) -> **New +** -> **Web Service**.
3. Conecta tu repositorio y configura:
   - **Root Directory:** `Server`
   - **Build Command:** `npm install`
   - **Start Command:** `npm start`
   - **Plan:** `Free`
4. Al terminar el deploy, Render te dará una URL HTTPS como:
   `https://recolector-gemas-server.onrender.com`
5. En el juego, en el campo **URL del Servidor**, cambia `https://` por `wss://`:
   `wss://recolector-gemas-server.onrender.com`
   *(Es obligatorio usar `wss://` si subes el juego en WebGL a itch.io).*
