from pydantic import BaseModel, Field
from typing import Optional, List, Dict, Any
from datetime import datetime

class CustomerSummaryRequest(BaseModel):
    customer_id: str
    customer_name: str
    customer_email: Optional[str] = None
    customer_phone: Optional[str] = None
    purchase_history: List[Dict[str, Any]] = Field(default_factory=list)
    total_spent: float = 0
    purchase_count: int = 0
    last_purchase_date: Optional[datetime] = None
    days_since_last_purchase: Optional[int] = None

class CustomerSummaryResponse(BaseModel):
    summary: str
    purchase_profile: str
    satisfaction_score: float  # 0-1
    churn_risk: str  # low, medium, high
    repurchase_probability: float  # 0-1
    next_best_action: str
    insights: List[str] = Field(default_factory=list)
