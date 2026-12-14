from pydantic import SecretStr, field_validator
from pydantic_settings import BaseSettings, SettingsConfigDict

MIN_INTERNAL_TOKEN_LENGTH = 32


class Settings(BaseSettings):
    """Service settings from `LOINCFORGE_*` environment variables, then `.env` in the working directory."""

    # Errors never echo the input, so a rejected token never reaches a log. A shared .env may hold other services'
    # keys, so unknown keys are ignored instead of stopping the service.
    model_config = SettingsConfigDict(
        env_prefix="LOINCFORGE_", env_file=".env", extra="ignore", hide_input_in_errors=True
    )

    internal_token: SecretStr

    @field_validator("internal_token")
    @classmethod
    def _token_is_long_enough(cls, token: SecretStr) -> SecretStr:
        # SecretStr takes no length constraint, so the minimum is checked here.
        if len(token.get_secret_value()) < MIN_INTERNAL_TOKEN_LENGTH:
            raise ValueError(f"must be at least {MIN_INTERNAL_TOKEN_LENGTH} characters")
        return token
