from schemas.crm import GenerateMessageRequest, GenerateMessageResponse
from services.openai_service import OpenAIService

class MessageGeneratorService:
    def __init__(self):
        self.openai = OpenAIService()
    
    async def generate(self, request: GenerateMessageRequest) -> GenerateMessageResponse:
        """Generate personalized message for CRM automation."""
        
        variables_str = ", ".join([f"{k}={v}" for k, v in request.template_variables.items()])
        
        prompt = f"""
Generate a personalized {request.tone} message for an optical store customer.

Customer: {request.customer_name}
Profile: {request.customer_profile or 'N/A'}
Product: {request.product_name or 'N/A'}
Workflow Stage: {request.workflow_stage}
Variables: {variables_str}

Generate:
1. A personalized message (WhatsApp/Email format)
2. Subject line (if email)
3. Personalization level (low, medium, high)
4. Confidence score (0-1)

Respond in JSON format.
"""
        
        response = await self.openai.complete(prompt)
        
        return GenerateMessageResponse(
            message=response.get("message", ""),
            subject=response.get("subject"),
            personalization_level=response.get("personalization_level", "medium"),
            confidence=response.get("confidence", 0.5)
        )
