"""Демонстрация выдачи вещи на локальном стенде с учебными данными."""
import argparse
import json
from datetime import date
from urllib.error import HTTPError
from urllib.request import ProxyHandler, Request, build_opener


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=18080)
    port = parser.parse_args().port
    client = build_opener(ProxyHandler({}))

    def request(method, path, expected, token=None, data=None):
        headers = {"Content-Type": "application/json"}
        if token:
            headers["Authorization"] = "Bearer " + token
        body = json.dumps(data).encode() if data is not None else None
        req = Request(f"http://127.0.0.1:{port}{path}", body, headers, method=method)
        try:
            response = client.open(req, timeout=10)
        except HTTPError as err:
            response = err
        with response:
            print(f"{method} {path}  {response.status}")
            if response.status != expected:
                raise RuntimeError(f"Ожидался HTTP {expected}, получен {response.status}")
            raw = response.read()
            return json.loads(raw) if raw else None

    def login(name):
        return request("POST", "/api/auth/login", 200,
                       data={"login": name, "password": "demo-only-not-secret"})["accessToken"]

    if request("GET", "/health", 200)["status"] != "ok":
        raise RuntimeError("Сервис не готов")
    user, staff, responsible = (login(name) for name in ("user2", "staff1", "resp1"))
    item = request("POST", "/api/items", 201, staff, {
        "category": "Зонт", "foundPlace": "Холл", "foundOn": date.today().isoformat(),
        "publicDescription": "Складной зонт", "hiddenDetails": "Синяя ручка"
    })
    item_url = f"/api/items/{item['id']}"
    public = request("GET", item_url, 200, user)
    if "hiddenDetails" in public or item["hiddenDetails"] in public.values():
        raise RuntimeError("В публичном описании видны приметы")
    claim = request("POST", "/api/claims", 201, user, {
        "itemId": item["id"], "description": "Синяя ручка", "contact": "demo@example.org"
    })
    approve_url = f"/api/claims/{claim['id']}/approve"
    request("POST", approve_url, 200, responsible)
    request("GET", item_url, 404, user)
    issued = request("GET", item_url, 200, staff)
    if (issued["status"], issued["issuedTo"], issued["issuedBy"]) != ("Issued", "user2", "resp1"):
        raise RuntimeError("Запись о выдаче не совпала с заявкой")
    request("POST", approve_url, 409, responsible)
    print("Сценарий пройден. Вещь выдана user2, повторная выдача отклонена.")


if __name__ == "__main__":
    main()
