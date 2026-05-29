from pydantic import BaseModel, Field
from typing import Optional, List, Dict, Any

class CampaignSuggestionRequest(BaseModel):
    segment_name: str
    segment_criteria: Dict[str, Any]
    customer_count: int
    customer_data: List[Dict[str, Any]] = Field(default_factory=list)
    business_goal: str

class CampaignSuggestionResponse(BaseModel):
    suggested_campaigns: List[Dict[str, Any]] = Field(default_factory=list)
    recommended_channels: List[str] = Field(default_factory=list)
    optimal_timing: Optional[str] = None
    expected_conversion_rate: Optional[float] = None
    reasoning: str
