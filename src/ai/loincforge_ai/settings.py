from pathlib import Path

from pydantic import SecretStr, field_validator
from pydantic_settings import BaseSettings, SettingsConfigDict

MIN_INTERNAL_TOKEN_LENGTH = 32
# src/ai/.env, found from any working directory (uv run --project, an IDE, the AppHost).
ENV_FILE = Path(__file__).resolve().parents[1] / ".env"


class Settings(BaseSettings):
    """Service settings from `LOINCFORGE_*` environment variables, then `src/ai/.env`."""

    # Errors never echo the input, so a rejected token never reaches a log. A shared .env may hold other services'
    # keys, so unknown keys are ignored instead of stopping the service.
    model_config = SettingsConfigDict(
        env_prefix="LOINCFORGE_", env_file=ENV_FILE, extra="ignore", hide_input_in_errors=True
    )

    internal_token: SecretStr

    @field_validator("internal_token")
    @classmethod
    def _token_is_long_enough(cls, token: SecretStr) -> SecretStr:
        # SecretStr takes no length constraint, so the minimum is checked here.
        if len(token.get_secret_value()) < MIN_INTERNAL_TOKEN_LENGTH:
            raise ValueError(f"must be at least {MIN_INTERNAL_TOKEN_LENGTH} characters")
        return token
