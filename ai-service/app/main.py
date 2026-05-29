from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from routers import customer_ai, crm_ai, campaign_ai
from core.config import settings
from core.logging import setup_logging

# Setup logging
setup_logging()

# Create FastAPI app
app = FastAPI(
    title="Otica AI Service",
    description="AI-powered CRM and post-sales automation service for optical stores",
    version="1.0.0",
    docs_url="/docs",
    redoc_url="/redoc"
)

# CORS middleware
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],  # Configure appropriately for production
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Include routers
app.include_router(customer_ai.router, prefix="/ai/customer", tags=["Customer AI"])
app.include_router(crm_ai.router, prefix="/ai/crm", tags=["CRM AI"])
app.include_router(campaign_ai.router, prefix="/ai/campaign", tags=["Campaign AI"])

# Health check
@app.get("/health")
async def health_check():
    return {"status": "healthy", "service": "otica-ai-service"}

@app.get("/")
async def root():
    return {
        "service": "Otica AI Service",
        "version": "1.0.0",
        "docs": "/docs"
    }

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8001)
