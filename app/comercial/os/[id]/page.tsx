import OSWorkspace from "@/components/optical/OSWorkspace";

export default function EditOpticalServiceOrderPage({ params }: { params: { id: string } }) {
  return <OSWorkspace id={params.id} />;
}
