from fastapi import APIRouter, Depends, HTTPException
from schemas.customer import CustomerSummaryRequest, CustomerSummaryResponse
from services.customer_summary_service import CustomerSummaryService
from core.security import verify_api_key

router = APIRouter()

@router.post("/summary", response_model=CustomerSummaryResponse)
async def generate_customer_summary(
    request: CustomerSummaryRequest,
    api_key: str = Depends(verify_api_key)
):
    """Generate AI-powered customer summary with insights and recommendations."""
    try:
        service = CustomerSummaryService()
        result = await service.generate_summary(request)
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))
