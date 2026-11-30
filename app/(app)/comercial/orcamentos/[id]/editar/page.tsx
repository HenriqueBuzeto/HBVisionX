"use client";;
import { use } from "react";

import { QuoteBuilder } from "@/features/commercial/quotes/components/QuoteBuilder";

export default function EditQuotePage(props: { params: Promise<{ id: string }> }) {
  const params = use(props.params);
  return <QuoteBuilder mode="edit" quoteId={params.id} />;
}
