"use client";

import { QuoteBuilder } from "@/features/commercial/quotes/components/QuoteBuilder";

export default function EditQuotePage({ params }: { params: { id: string } }) {
  return <QuoteBuilder mode="edit" quoteId={params.id} />;
}
