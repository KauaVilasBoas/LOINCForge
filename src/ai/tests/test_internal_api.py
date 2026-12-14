from pathlib import Path

import pytest
from fastapi.testclient import TestClient
from pydantic import ValidationError
from starlette.testclient import WebSocketDenialResponse

from loincforge_ai.api.app import create_app
from loincforge_ai.settings import ENV_FILE, Settings

TOKEN_HEADER = "X-LoincForge-Internal-Token"  # noqa: S105 - a header name, not a secret
VALID_TOKEN = "t" * 32


@pytest.fixture(autouse=True)
def no_env_file(monkeypatch: pytest.MonkeyPatch) -> None:
    # A developer's src/ai/.env never reaches a test: the suite runs the same on every machine.
    monkeypatch.setitem(Settings.model_config, "env_file", None)


@pytest.fixture
def client() -> TestClient:
    return TestClient(create_app(Settings(internal_token=VALID_TOKEN)))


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


def test_app_refuses_to_start_without_the_internal_token(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.delenv("LOINCFORGE_INTERNAL_TOKEN", raising=False)

    with pytest.raises(ValidationError):
        create_app()


def test_app_refuses_a_token_shorter_than_32_characters(monkeypatch: pytest.MonkeyPatch) -> None:
    short_token = "s" * 31
    monkeypatch.setenv("LOINCFORGE_INTERNAL_TOKEN", short_token)

    with pytest.raises(ValidationError) as error:
        create_app()

    assert short_token not in str(error.value)


@pytest.mark.parametrize(
    "token",
    ["t" * 32 + " ", " " + "t" * 32, "t" * 16 + " " + "t" * 16, "t" * 32 + "\t", "é" * 32],
    ids=["trailing space", "leading space", "inner space", "tab", "non-ASCII"],
)
def test_settings_refuse_a_token_that_cannot_travel_in_a_header(token: str) -> None:
    # Servers trim the edges of a header value and .NET's HttpClient refuses non-ASCII: every call would get 401.
    with pytest.raises(ValidationError) as error:
        Settings(internal_token=token)

    assert token not in str(error.value)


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


def test_the_env_file_is_found_next_to_the_package_from_any_working_directory() -> None:
    # A relative path would follow the working directory: uv run --project, an IDE or the AppHost would miss it.
    assert ENV_FILE == Path(__file__).resolve().parents[1] / ".env"
