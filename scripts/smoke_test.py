"""HTTP workflow checks against an isolated, disposable SQLite database.
Run with --preview to keep the verified app open until Enter is pressed.
"""
import datetime
import html
import http.cookiejar
import os
from pathlib import Path
import re
import socket
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
local_sdk = ROOT / ".tools" / "dotnet" / "dotnet.exe"
dotnet = str(local_sdk) if local_sdk.exists() else "dotnet"
checks = 0


def check(condition, name):
    global checks
    if not condition:
        raise AssertionError(name)
    checks += 1
    print("PASS:", name, flush=True)


with tempfile.TemporaryDirectory(prefix="pansiyon-http-") as temporary:
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    base = f"http://127.0.0.1:{port}"
    environment = os.environ.copy()
    environment.update({
        "ASPNETCORE_ENVIRONMENT": "Development",
        "ASPNETCORE_URLS": base,
        "ConnectionStrings__Pansiyon": f"Data Source={Path(temporary) / 'smoke.db'}",
        "DataProtection__KeyDirectory": str(Path(temporary) / "keys"),
        "DOTNET_ROOT": str(local_sdk.parent) if local_sdk.exists() else environment.get("DOTNET_ROOT", ""),
    })
    log = open(Path(temporary) / "server.log", "w+", encoding="utf-8")
    server = subprocess.Popen(
        [dotnet, str(ROOT / "Pansiyon.Web/bin/Debug/net10.0/Pansiyon.Web.dll")],
        cwd=ROOT / "Pansiyon.Web", env=environment, stdout=log, stderr=subprocess.STDOUT,
        creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0,
    )
    cookies = http.cookiejar.CookieJar()
    client = urllib.request.build_opener(urllib.request.ProxyHandler({}), urllib.request.HTTPCookieProcessor(cookies))

    def get(path):
        return client.open(base + path, timeout=10)

    def body(path):
        return get(path).read().decode("utf-8")

    def token(page):
        match = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', page)
        if not match:
            raise AssertionError("Antiforgery token missing")
        return html.unescape(match.group(1))

    def post(path, values, page=None):
        values = dict(values)
        if page is not None:
            values["__RequestVerificationToken"] = token(page)
        return client.open(base + path, urllib.parse.urlencode(values).encode(), timeout=10)

    try:
        for _ in range(120):
            if server.poll() is not None:
                raise RuntimeError("Server stopped before startup")
            try:
                response = get("/")
                break
            except urllib.error.URLError:
                time.sleep(0.25)
        else:
            raise RuntimeError("Server startup timed out")
        check(response.url.endswith("/Setup"), "Anonymous access requires initial setup")
        setup = response.read().decode("utf-8")
        response = post("/Setup", {"Username": "qa-manager", "Password": "Temporary-QA-Only-123!", "ConfirmPassword": "Temporary-QA-Only-123!"}, setup)
        check(response.url.endswith("/Login"), "First administrator setup succeeds")
        for _ in range(12):
            check_response = get("/Login")
        check(check_response.status == 200, "Login page reads do not consume submission rate limit")
        response = post("/Login", {"Username": "qa-manager", "Password": "Temporary-QA-Only-123!"}, response.read().decode("utf-8"))
        dashboard = response.read().decode("utf-8")
        check("Her şey kontrolünüz altında" in dashboard, "Login opens authenticated dashboard")
        check(get("/Setup").url.endswith("/"), "Setup closes once administrator exists")
        for path in ["/Rooms", "/Bookings", "/Bookings/Edit", "/Finance", "/Messages"]:
            check(get(path).status == 200, f"Page loads: {path}")
        try:
            post("/Messages", {"Sender": "CSRF", "Text": "must not save"})
            raise AssertionError("Missing CSRF token was accepted")
        except urllib.error.HTTPError as error:
            check(error.code == 400, "POST without antiforgery token rejected")
        today = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=3))).date()
        values = {
            "Input.Id": "0", "Input.Version": "00000000-0000-0000-0000-000000000000",
            "Input.FirstName": "O'Neil", "Input.LastName": "Örnek", "Input.Gender": "",
            "Input.Phone": "05321234567", "Input.Email": "guest@example.test", "Input.IdentityNumber": "12345678901",
            "Input.RoomId": "101", "Input.NightlyRate": "1500,50", "Input.CheckIn": today.isoformat(),
            "Input.CheckOut": (today + datetime.timedelta(days=3)).isoformat(),
        }
        response = post("/Bookings/Edit", values, body("/Bookings/Edit"))
        listing = response.read().decode("utf-8")
        check("/Bookings" in response.url and not response.url.endswith("Edit"), "Booking POST redirects after save")
        check("4.501,50" in listing, "Turkish decimal price calculated exactly")
        check("12345678901" not in listing, "Identity number absent from customer list")
        response = post("/Bookings/Edit", values, body("/Bookings/Edit"))
        check("Bu oda" in response.read().decode("utf-8"), "Overlapping booking blocked in HTTP workflow")
        check("Dolu / rezerve" in body("/Rooms"), "Room availability reflects saved stay")
        response = post("/Finance", {"Input.Category": "Internet", "Input.Amount": "40000,75", "Input.Date": today.isoformat(), "Input.Description": "İnternet faturası"}, body("/Finance"))
        check("40.000,75" in response.read().decode("utf-8"), "Expense above Int16 range saves and reports")
        payload = "<script>alert('test')</script>"
        response = post("/Messages", {"Sender": "QA misafir", "Text": payload}, body("/Messages"))
        messages = response.read().decode("utf-8")
        check(payload not in messages and "&lt;script&gt;" in messages, "Message content is HTML-escaped")
        response = post("/Logout", {}, body("/"))
        check(response.url.endswith("/Login"), "POST logout ends session")
        check("/Login" in get("/Bookings").url, "Private customer list protected after logout")
        print(f"All {checks} HTTP checks passed.", flush=True)
        if "--preview" in sys.argv:
            # Only the disposable QA instance uses these public test credentials.
            print(f"PREVIEW: {base} | qa-manager / Temporary-QA-Only-123!", flush=True)
            input("Press Enter to stop the disposable preview.\n")
    except Exception:
        log.flush()
        log.seek(0)
        print(log.read(), file=sys.stderr)
        raise
    finally:
        server.terminate()
        try:
            server.wait(timeout=10)
        except subprocess.TimeoutExpired:
            server.kill()
            server.wait()
        log.close()
