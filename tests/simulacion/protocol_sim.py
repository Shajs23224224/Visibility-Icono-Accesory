"""Modelo del protocolo para probar el ALGORITMO de sincronización (port de VisibilitySession.cs
y Plugin.cs). El cliente y TShock están modelados según supuestos (ver INVESTIGACION.md):
NO sustituye pruebas en un servidor real.   python3 protocol_sim.py"""
import random
from collections import deque

pop = lambda x: bin(x).count("1")


class Session:
    def __init__(s, db):
        s.db, s.m, s.before = db, [db.get(i) for i in range(3)], None

    def store(s, l, v):
        s.m[l] = v
        s.db[l] = v

    def activate(s, l, server):
        if s.m[l] is None:
            s.store(l, server)
        s.before = server
        return s.m[l]

    def switch(s, l, client, server, same, playing):
        if not playing:
            s.before = None
            return s.m[l] if s.m[l] is not None else (server if same else None)
        if s.m[l] is None:
            s.store(l, client)
        s.before = client
        return s.m[l]

    def changed(s, l, obs):
        t = s.m[l]
        if s.before is not None and t is not None and obs != t:
            stale = pop(obs ^ t) > 1
            result = t ^ (obs ^ s.before) if stale else obs
            s.before = obs if stale else None
            s.store(l, result)
            return result
        s.before = None
        s.store(l, obs)
        return None


class World:
    def __init__(w, rng):
        w.rng, w.db, w.ssc = rng, {}, (0, 0)
        w.connect()

    def connect(w):
        """Reconexión (o reinicio del servidor: solo sobreviven db y ssc)."""
        w.up, w.down = deque(), deque()
        local = [w.rng.randrange(128) << 3 for _ in range(3)]  # .plr del cliente: obsoleto
        w.c_cur, w.c = w.rng.randrange(3), local
        w.cur, mask = w.ssc
        w.srv = [0, 0, 0]
        w.srv[w.cur] = mask
        w.playing = False
        w.down.extend([("switch", w.cur, mask), ("info", mask)])  # RestoreCharacter
        w.s = Session(w.db)                                       # login UUID
        while w.down or w.up:
            w.step()
        w.playing = True                                          # greet
        w.srv[w.cur] = w.s.activate(w.cur, w.srv[w.cur])
        w.down.append(("info", w.srv[w.cur]))

    # acciones del usuario
    def toggle(w, bit):
        w.c[w.c_cur] ^= 1 << bit
        w.up.append(("info", w.c[w.c_cur]))

    def select(w, l):
        if l != w.c_cur:
            w.c_cur = l
            w.up.append(("switch", l, w.c[l]))

    def step(w):
        q = [x for x in (w.up, w.down) if x]
        if not q:
            return
        q = w.rng.choice(q)
        p = q.popleft()
        if q is w.down:
            if p[0] == "switch":                 # 147: cambia (y hace eco) antes de leer la máscara
                w.select(p[1])
                w.c[w.c_cur] = p[2]
            else:                                # PlayerInfo: solo el loadout activo
                w.c[w.c_cur] = p[1]
        elif p[0] == "switch":
            l, cm = p[1], p[2]
            forced = w.s.switch(l, cm, w.srv[w.cur], w.cur == l, w.playing)
            w.cur = l
            w.srv[l] = cm if forced is None else forced
            if forced is not None and w.playing:
                w.down.append(("info", forced))
        else:
            w.srv[w.cur] = p[1]
            if w.playing:
                merged = w.s.changed(w.cur, p[1])
                if merged is not None:
                    w.srv[w.cur] = merged
                    w.down.append(("info", merged))

    def drain(w):
        for _ in range(500):
            if not (w.up or w.down):
                w.ssc = (w.cur, w.srv[w.cur])
                return
            w.step()
        raise AssertionError("bucle de sincronización")


def sequential(seed):
    """Acciones de una en una: lo que ve el usuario debe coincidir siempre con lo que eligió."""
    rng = random.Random(seed)
    w = World(rng)
    w.drain()
    truth = {w.cur: w.c[w.c_cur]}
    for _ in range(80):
        a = rng.random()
        if a < 0.4:
            bit = rng.randrange(3, 10)
            w.toggle(bit)
            truth[w.c_cur] ^= 1 << bit
        elif a < 0.85:
            w.select(rng.randrange(3))
        else:
            w.connect()
        w.drain()
        truth.setdefault(w.c_cur, w.c[w.c_cur])
        assert w.c_cur == w.cur, (seed, "loadout")
        assert w.c[w.c_cur] == truth[w.cur] == w.srv[w.cur] == w.db[w.cur], (seed, w.cur)


def concurrent(seed):
    """Clics y cambios con paquetes en vuelo: debe terminar y converger."""
    rng = random.Random(seed)
    w = World(rng)
    for _ in range(100):
        a = rng.random()
        if a < 0.15:
            w.toggle(rng.randrange(3, 10))
        elif a < 0.3:
            w.select(rng.randrange(3))
        else:
            w.step()
    w.drain()
    w.select((w.c_cur + 1) % 3); w.drain()
    w.select((w.c_cur + 2) % 3); w.drain()
    return w.c_cur == w.cur and w.c[w.c_cur] == w.srv[w.cur] == w.db[w.cur]


def click_in_flight():
    """Clic justo después de cambiar de loadout, antes de que llegue la corrección."""
    for stored in range(0, 1024, 8):
        for bit in range(3, 10):
            w = World(random.Random(1))
            w.drain()
            other = (w.c_cur + 1) % 3
            w.db.clear()
            w.db[other] = stored
            w.s.m = [w.db.get(i) for i in range(3)]
            w.select(other)
            w.toggle(bit)
            w.drain()
            assert w.c[w.c_cur] == w.srv[w.cur] == w.db[w.cur], (stored, bit)


click_in_flight()
print("clic en vuelo: todas las combinaciones convergen")
for seed in range(5000):
    sequential(seed)
print("secuencial: 5000 escenarios OK")
bad = [s for s in range(20000) if not concurrent(s)]
print(f"concurrente: {20000 - len(bad)}/20000 convergen; fallos: {bad[:5]}")
