from schemas.customer import CustomerSummaryRequest, CustomerSummaryResponse
from services.openai_service import OpenAIService
from typing import List

class CustomerSummaryService:
    def __init__(self):
        self.openai = OpenAIService()
    
    async def generate_summary(self, request: CustomerSummaryRequest) -> CustomerSummaryResponse:
        """Generate AI-powered customer summary with insights."""
        
        # Build prompt for customer analysis
        prompt = self._build_summary_prompt(request)
        
        # Call OpenAI
        response = await self.openai.complete(prompt)
        
        # Parse response (simplified - in production use structured output)
        return CustomerSummaryResponse(
            summary=response.get("summary", ""),
            purchase_profile=response.get("purchase_profile", "unknown"),
            satisfaction_score=response.get("satisfaction_score", 0.5),
            churn_risk=response.get("churn_risk", "medium"),
            repurchase_probability=response.get("repurchase_probability", 0.5),
            next_best_action=response.get("next_best_action", "contact_customer"),
            insights=response.get("insights", [])
        )
    
    def _build_summary_prompt(self, request: CustomerSummaryRequest) -> str:
        """Build prompt for customer summary generation."""
        return f"""
Analyze this optical store customer and provide insights:

Customer: {request.customer_name}
Total Spent: R$ {request.total_spent:.2f}
Purchase Count: {request.purchase_count}
Days Since Last Purchase: {request.days_since_last_purchase or 'N/A'}

Recent Purchases:
{self._format_purchases(request.purchase_history)}

Provide:
1. A concise customer summary (2-3 sentences)
2. Purchase profile (e.g., "premium", "regular", "occasional")
3. Satisfaction score (0-1)
4. Churn risk (low, medium, high)
5. Repurchase probability (0-1)
6. Next best action
7. 3-5 key insights

Respond in JSON format.
"""
    
    def _format_purchases(self, purchases: List) -> str:
        """Format purchase history for prompt."""
        if not purchases:
            return "No recent purchases"
        return "\n".join([f"- {p.get('product_name', 'Unknown')}: R$ {p.get('total', 0):.2f}" for p in purchases[:5]])
