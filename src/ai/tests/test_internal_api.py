from pathlib import Path

import pytest
from fastapi.testclient import TestClient
from pydantic import ValidationError
from starlette.testclient import WebSocketDenialResponse

from loincforge_ai.api.app import create_app
from loincforge_ai.settings import Settings

TOKEN_HEADER = "X-LoincForge-Internal-Token"  # noqa: S105 - a header name, not a secret
VALID_TOKEN = "t" * 32


@pytest.fixture
def client() -> TestClient:
    return TestClient(create_app(Settings(internal_token=VALID_TOKEN)))


@pytest.fixture
def no_env_file(monkeypatch: pytest.MonkeyPatch, tmp_path: Path) -> None:
    # Settings read .env from the working directory; an empty folder keeps a developer's .env out of the test.
    monkeypatch.chdir(tmp_path)


def test_health_answers_200_with_the_internal_token(client: TestClient) -> None:
    response = client.get("/health", headers={TOKEN_HEADER: VALID_TOKEN})

    assert response.status_code == 200
    assert response.json() == {"status": "ok"}


def test_request_without_the_token_gets_401(client: TestClient) -> None:
    assert client.get("/health").status_code == 401


def test_request_with_a_wrong_token_gets_401(client: TestClient) -> None:
    assert client.get("/health", headers={TOKEN_HEADER: "w" * 32}).status_code == 401


def test_unknown_path_without_the_token_gets_401_not_404(client: TestClient) -> None:
    assert client.get("/no-such-path").status_code == 401


def test_openapi_docs_are_not_served(client: TestClient) -> None:
    for path in ("/docs", "/redoc", "/openapi.json"):
        assert client.get(path, headers={TOKEN_HEADER: VALID_TOKEN}).status_code == 404


def test_websocket_without_the_token_is_denied_with_401(client: TestClient) -> None:
    with pytest.raises(WebSocketDenialResponse) as denial, client.websocket_connect("/health"):
        pass

    assert denial.value.status_code == 401


@pytest.mark.usefixtures("no_env_file")
def test_app_refuses_to_start_without_the_internal_token(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.delenv("LOINCFORGE_INTERNAL_TOKEN", raising=False)

    with pytest.raises(ValidationError):
        create_app()


@pytest.mark.usefixtures("no_env_file")
def test_app_refuses_a_token_shorter_than_32_characters(monkeypatch: pytest.MonkeyPatch) -> None:
    short_token = "s" * 31
    monkeypatch.setenv("LOINCFORGE_INTERNAL_TOKEN", short_token)

    with pytest.raises(ValidationError) as error:
        create_app()

    assert short_token not in str(error.value)


@pytest.mark.usefixtures("no_env_file")
def test_app_takes_the_token_from_the_environment(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.setenv("LOINCFORGE_INTERNAL_TOKEN", VALID_TOKEN)

    response = TestClient(create_app()).get("/health", headers={TOKEN_HEADER: VALID_TOKEN})

    assert response.status_code == 200


def test_the_env_example_placeholder_cannot_start_the_service(monkeypatch: pytest.MonkeyPatch) -> None:
    # A .env copied from the example as is must fail, never run with a token published in the repository.
    monkeypatch.delenv("LOINCFORGE_INTERNAL_TOKEN", raising=False)

    with pytest.raises(ValidationError):
        Settings(_env_file=Path(__file__).parents[1] / ".env.example")


def test_settings_ignore_unknown_keys_in_the_env_file(monkeypatch: pytest.MonkeyPatch, tmp_path: Path) -> None:
    # One .env may carry other services' keys; they must not stop this service from starting.
    monkeypatch.delenv("LOINCFORGE_INTERNAL_TOKEN", raising=False)
    env_file = tmp_path / ".env"
    env_file.write_text(f"LOINCFORGE_INTERNAL_TOKEN={VALID_TOKEN}\nHF_TOKEN=x\nLOINCFORGE_DATABASE_URL=x\n")

    settings = Settings(_env_file=env_file)

    assert settings.internal_token.get_secret_value() == VALID_TOKEN


def test_settings_never_show_the_token() -> None:
    settings = Settings(internal_token=VALID_TOKEN)

    assert VALID_TOKEN not in repr(settings)
    assert VALID_TOKEN not in str(settings)
