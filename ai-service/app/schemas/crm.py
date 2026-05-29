from pydantic import BaseModel, Field
from typing import Optional, List, Dict, Any

class ClassifyResponseRequest(BaseModel):
    message: str
    customer_id: Optional[str] = None
    context: Optional[Dict[str, Any]] = Field(default_factory=dict)

class ClassifyResponseResponse(BaseModel):
    sentiment: str  # positive, neutral, negative
    sentiment_score: float  # 0-1
    intent: str  # purchase, support, complaint, inquiry, other
    urgency: str  # low, medium, high
    needs_human_intervention: bool
    suggested_response: Optional[str] = None
    confidence: float  # 0-1

class GenerateMessageRequest(BaseModel):
    customer_name: str
    customer_profile: Optional[str] = None
    product_name: Optional[str] = None
    workflow_stage: str
    template_variables: Dict[str, Any] = Field(default_factory=dict)
    tone: str = "professional"  # professional, casual, friendly

class GenerateMessageResponse(BaseModel):
    message: str
    subject: Optional[str] = None
    personalization_level: str  # low, medium, high
    confidence: float  # 0-1
