import type { CrmMessage } from "@/features/crm/types";
import { MockWhatsAppProvider, type WhatsAppProvider, type WhatsAppSendPayload } from "./provider";

export class WhatsAppService {
  private provider: WhatsAppProvider;

  constructor(provider: WhatsAppProvider = new MockWhatsAppProvider()) {
    this.provider = provider;
  }

  async send(payload: WhatsAppSendPayload): Promise<Pick<CrmMessage, "providerMessageId" | "status">> {
    return this.provider.send(payload);
  }
}
