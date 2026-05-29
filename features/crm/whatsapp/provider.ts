import type { CrmMessage, CrmMessageStatus } from "@/features/crm/types";

export type WhatsAppSendPayload = {
  customerId: string;
  to: string;
  body: string;
  templateName?: string;
};

export type WhatsAppProvider = {
  name: string;
  send(payload: WhatsAppSendPayload): Promise<Pick<CrmMessage, "providerMessageId" | "status">>;
};

export class MockWhatsAppProvider implements WhatsAppProvider {
  name = "mock";

  async send(): Promise<{ providerMessageId?: string; status: CrmMessageStatus }> {
    await new Promise((r) => setTimeout(r, 250));
    return {
      providerMessageId: `mock_${Math.random().toString(16).slice(2)}`,
      status: "sent"
    };
  }
}
