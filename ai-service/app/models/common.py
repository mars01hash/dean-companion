"""Shared Pydantic conventions for request/response models.

Conventions:
* Python attributes are snake_case; JSON is camelCase (matches the .NET API).
* Unknown fields in requests are rejected (`extra="forbid"`).
* Timestamps are timezone-aware UTC.
"""

from datetime import datetime
from typing import Literal

from pydantic import BaseModel, ConfigDict
from pydantic.alias_generators import to_camel


class ApiModel(BaseModel):
    """Base class for all API request and response models."""

    model_config = ConfigDict(
        alias_generator=to_camel,
        populate_by_name=True,
        extra="forbid",
        frozen=True,
    )


class HealthResponse(ApiModel):
    status: Literal["Healthy", "Degraded", "Unhealthy"]
    service: str
    version: str
    environment: str
    timestamp_utc: datetime
