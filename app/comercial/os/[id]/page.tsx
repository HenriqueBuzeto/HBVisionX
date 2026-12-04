import React from "react";
import OSWorkspace from "@/components/optical/OSWorkspace";

export default async function EditOpticalServiceOrderPage(props: { params: Promise<{ id: string }> }) {
  const params = await props.params;
  return <OSWorkspace id={params.id} />;
}
