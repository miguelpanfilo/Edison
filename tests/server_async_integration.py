"""Run after dotnet build Edison.sln: python3 tests/server_async_integration.py."""
import os
from pathlib import Path
import socket
import subprocess
import tempfile
import time
from contextlib import ExitStack

ROOT = Path(__file__).resolve().parents[1]


def field(value):
    return f"{len(value):04d}{value}"


def send(client, command, data=""):
    body = data.encode("utf-8")
    client.sendall(f"REQ{command:02d}".encode() + len(body).to_bytes(2, "big") + body)


def exact(client, length):
    data = b""
    while len(data) < length:
        block = client.recv(length - len(data))
        assert block, "Unexpected EOF"
        data += block
    return data


def response(client, command, status="00"):
    header = exact(client, 7)
    assert header[:5] == f"RES{command:02d}".encode()
    body = exact(client, int.from_bytes(header[5:], "big")).decode()
    assert body.startswith(field(status)), body
    return body


def wait_until(predicate):
    deadline = time.monotonic() + 5
    while not predicate():
        assert time.monotonic() < deadline, "Timed out"
        time.sleep(0.02)


def main():
    with tempfile.TemporaryDirectory() as directory, ExitStack() as stack:
        with socket.socket() as probe:
            probe.bind(("127.0.0.1", 0))
            port = probe.getsockname()[1]
        env = dict(os.environ, EDISON_PUERTO=str(port), EDISON_DB_CONN="integration-test",
                   EDISON_CARPETA_IMAGENES=directory, EDISON_CARGAR_DATOS="true")
        log = stack.enter_context(open(Path(directory) / "server.log", "w+"))
        process = subprocess.Popen(["dotnet", str(ROOT / "Edison.Server/bin/Debug/net8.0/Edison.Server.dll")],
                                   env=env, stdin=subprocess.DEVNULL, stdout=log, stderr=log)
        try:
            def connect():
                return stack.enter_context(socket.create_connection(("127.0.0.1", port), timeout=5))

            def ready():
                assert process.poll() is None, "Server exited during startup"
                try:
                    with socket.create_connection(("127.0.0.1", port), timeout=0.1):
                        return True
                except ConnectionRefusedError:
                    return False

            wait_until(ready)
            idle = connect()
            idle.sendall(b"RE")
            active = connect()
            send(active, 13, field("BYD Dolphin"))
            response(active, 13)
            idle.close()
            send(active, 2, field("demo1") + field("demo1234"))
            response(active, 2)

            payload = bytes(range(256)) * 20
            send(active, 15, field("BYD Dolphin") + field(".png") + field(str(len(payload))))
            active.sendall(payload)
            response(active, 15)
            send(active, 16, field("BYD Dolphin"))
            response(active, 16)
            assert exact(active, len(payload)) == payload

            rejected = connect()
            send(rejected, 15, field("BYD Dolphin") + field(".png") + field("3"))
            rejected.sendall(b"abc")
            response(rejected, 15, "03")
            send(rejected, 13, field("BYD Dolphin"))
            response(rejected, 13)

            send(active, 15, field("BYD Dolphin") + field(".png") + field("10000"))
            active.sendall(b"partial")
            temporary = Path(directory) / "BYD Dolphin.png.tmp"
            wait_until(temporary.exists)
            send(rejected, 13, field("BYD Dolphin"))
            response(rejected, 13)
            active.close()
            wait_until(lambda: not temporary.exists())
            assert (Path(directory) / "BYD Dolphin.png").read_bytes() == payload

            send(rejected, 2, field("demo2") + field("demo1234"))
            response(rejected, 2)
            send(rejected, 15, field("Tesla Model 3") + field(".png") + field("10000"))
            rejected.sendall(b"partial")
            canceled = Path(directory) / "Tesla Model 3.png.tmp"
            wait_until(canceled.exists)
            waiting = connect()
            process.terminate()
            assert process.wait(timeout=5) == 0
            assert not canceled.exists()
            assert waiting.recv(1) == b""
            print("PASS: concurrent clients, partial frames, image round-trip, rejected upload alignment,")
            print("      interrupted upload cleanup, original image preservation, SIGTERM during upload and idle read.")
        finally:
            if process.poll() is None:
                process.kill()
                process.wait(timeout=5)
            log.seek(0)
            print(log.read())


if __name__ == "__main__":
    main()
