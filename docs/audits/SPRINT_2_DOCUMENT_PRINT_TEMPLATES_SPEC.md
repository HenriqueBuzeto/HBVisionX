# Sprint 2.0 - Document Print Templates Specification

This specification defines the structural XML models and rendering rules for the print layouts of ÓticaSaaS. It covers receipts, slips, budget forms, and proof of transactions.

---

## 1. Document Engine Architecture

The print service is divided into three responsibilities to support flexible printer models:

```
[ XML Data Model ] ---> [ IDocumentTemplateService ] ---> [ HTML (Preview) ]
                                                     ---> [ ESC/POS (58mm/80mm Thermal) ]
                                                     ---> [ PDF (A4 Page Print) ]
```

- **`IDocumentTemplateService`**: Converts raw business entities into structured XML print templates.
- **`IDocumentRenderer`**: Takes the XML template and compiles it into the desired layout format (HTML, ESC/POS, or PDF).
- **`IPrintLayoutProvider`**: Manages styling rules (font sizes, line wrapping, borders).

---

## 2. Mandatory Document Types

Every print output is categorized to prevent layouts from blending:

1. `non_fiscal_sale_receipt`: Standard client sales receipt.
2. `simulated_nfce_receipt`: NFC-e copy explicitly marked as simulated.
3. `second_via_receipt`: Re-print indicator.
4. `cash_opening_receipt`: Opening checkout balance slip.
5. `cash_closing_receipt`: Final cashier totals slip.
6. `cash_withdrawal_receipt`: Record of sangria/withdrawals.
7. `cash_deposit_receipt`: Record of suprimento/deposits.
8. `receivable_payment_receipt`: Customer payment confirmation.
9. `receivable_reversal_receipt`: Estorno confirmation slip.
10. `payable_payment_receipt`: Supplier payment voucher.
11. `payable_reversal_receipt`: Supplier reversal voucher.
12. `budget_receipt`: Optical quote printout.
13. `order_service_receipt`: Job ticket for optical labs.
14. `installment_carnet`: Customer payment book (carnê).
15. `sale_cancellation_receipt`: Record of canceled sale.
16. `contingency_receipt`: Contingency indicator.
17. `cash_summary_report`: Financial cashier summary.

---

## 3. Visual Layout Guidelines

To maintain a premium user experience across all thermal printers (58mm, 80mm) and A4 sheets:

### Header Alignment
- Company info (Name, CNPJ, IE, Address, phone, WhatsApp) must be centered.
- Clear document label in bold (e.g., `*** VENDA NÃO FISCAL ***` or `*** DOCUMENTO FISCAL SIMULADO ***`).

### Separators
- Single-line dash (`--------------------------------`) for 58mm.
- Double-line dash (`================================================`) for 80mm.

### Columns
- Columns (Code, Description, Qty, Unit, Total) must align dynamically. Text must wrap gracefully instead of truncating.
- Right-align numeric values.

### Footer Disclaimers (Crucial)
- Any document of type `simulated_nfce_receipt` **must** render:
  ```
  ------------------------------------------------
  * DOCUMENTO FISCAL SIMULADO *
  * SEM VALIDADE FISCAL *
  * AMBIENTE DE SIMULACAO *
  Chave: SIMUL-0000-1111-2222-3333-4444-5555-6666
  Protocolo: SIMUL-123456
  ------------------------------------------------
  ```

- Any document printed under contingency must contain:
  ```
  ------------------------------------------------
  * EMITIDO EM CONTINGENCIA SIMULADA *
  * Transmissao Automatica Pendente *
  ------------------------------------------------
  ```

---

## 4. XML Template Schemas by Family

To avoid ad-hoc schemas, all printed documents must fit into one of the following XML structures:

### 4.1 Sale Receipts (`SaleReceiptTemplate`)
Used for `non_fiscal_sale_receipt`, `simulated_nfce_receipt`, and `second_via_receipt`.
```xml
<SaleReceiptTemplate>
  <Header>
    <CompanyName>Ótica Renata</CompanyName>
    <CNPJ>12.345.678/0001-99</CNPJ>
    <IE>999888777</IE>
    <Address>Rua Augusta, 1500 - São Paulo/SP</Address>
    <Phone>(11) 3214-5678</Phone>
    <WhatsApp>(11) 99999-8888</WhatsApp>
  </Header>
  <Sale>
    <Id>2945fa67-2734-4673-b34f-132ae47f8e8f</Id>
    <Number>001045</Number>
    <IssuedAt>2026-06-25T14:30:00Z</IssuedAt>
    <OperatorName>Operador Homologacao</OperatorName>
    <TerminalId>PDV-01</TerminalId>
    <IsSecondVia>false</IsSecondVia>
  </Sale>
  <Customer>
    <Name>Cliente Teste</Name>
    <CPF>111.222.333-44</CPF>
  </Customer>
  <Items>
    <Item>
      <Code>LENS-01</Code>
      <Description>Lente Multifocal Varilux Comfort</Description>
      <Qty>2</Qty>
      <UnitPrice>350.00</UnitPrice>
      <Total>700.00</Total>
    </Item>
  </Items>
  <Totals>
    <Subtotal>700.00</Subtotal>
    <Discount>50.00</Discount>
    <Total>650.00</Total>
  </Totals>
  <Payments>
    <Payment>
      <Method>pix</Method>
      <Amount>650.00</Amount>
    </Payment>
  </Payments>
  <Fiscal>
    <IsSimulated>true</IsSimulated>
    <Disclaimer>DOCUMENTO FISCAL SIMULADO - SEM VALIDADE FISCAL</Disclaimer>
    <AccessKey>SIMUL-2945-fa67-2734-4673-b34f-132ae47f8e8f</AccessKey>
    <Protocol>SIMUL-192837</Protocol>
    <Environment>simulated</Environment>
  </Fiscal>
</SaleReceiptTemplate>
```

### 4.2 Cash Receipts (`CashReceiptTemplate` & `FinancialReceiptTemplate`)
Used for payments (`receivable_payment_receipt`, `payable_payment_receipt`) and reversals.
```xml
<CashReceiptTemplate>
  <Header>
    <CompanyName>Ótica Renata</CompanyName>
    <CNPJ>12.345.678/0001-99</CNPJ>
  </Header>
  <Receipt>
    <Id>a9c24fe1-aff6-4163-8b96-8233bedb37d3</Id>
    <Type>Recebimento de Parcela</Type>
    <IsReversal>false</IsReversal>
    <IssuedAt>2026-06-25T14:35:00Z</IssuedAt>
    <OperatorName>Operador Homologacao</OperatorName>
  </Receipt>
  <Transaction>
    <OriginalPaymentId>11150b3e-faee-49e9-8967-46ab777d05b3</OriginalPaymentId>
    <CustomerName>Cliente Teste</CustomerName>
    <PaymentMethod>dinheiro</PaymentMethod>
    <Amount>250.00</Amount>
    <Notes>Recebimento proporcional em dinheiro</Notes>
  </Transaction>
</CashReceiptTemplate>
```

### 4.3 Cash Session Slips (`CashSessionReceiptTemplate`)
Used for `cash_opening_receipt` and `cash_closing_receipt`.
```xml
<CashSessionReceiptTemplate>
  <Header>
    <CompanyName>Ótica Renata</CompanyName>
  </Header>
  <Session>
    <Id>476da317-86af-40c8-be3a-70a9d4f34c36</Id>
    <OperatorName>Operador Homologacao</OperatorName>
    <OpenedAt>2026-06-25T14:26:00Z</OpenedAt>
    <ClosedAt>2026-06-25T18:00:00Z</ClosedAt>
    <Status>closed</Status>
  </Session>
  <Balances>
    <OpeningAmount>100.00</OpeningAmount>
    <ClosingAmount>350.00</ClosingAmount>
    <WithdrawalsTotal>0.00</WithdrawalsTotal>
    <DepositsTotal>0.00</DepositsTotal>
  </Balances>
</CashSessionReceiptTemplate>
```

### 4.4 Budgets (`BudgetTemplate`)
Used for `budget_receipt`.
```xml
<BudgetTemplate>
  <Header>
    <CompanyName>Ótica Renata</CompanyName>
  </Header>
  <Budget>
    <Id>505c04d3-5570-4d11-ac08-e3d8bbe1fbfc</Id>
    <Number>002049</Number>
    <ExpiresAt>2026-07-02T18:00:00Z</ExpiresAt>
  </Budget>
  <Customer>
    <Name>Cliente Teste</Name>
  </Customer>
  <Items>
    <Item>
      <Description>Armação Ray-Ban</Description>
      <Price>800.00</Price>
    </Item>
  </Items>
  <Totals>
    <Total>800.00</Total>
  </Totals>
</BudgetTemplate>
```

### 4.5 Optical Orders (`OpticalOrderTemplate`)
Used for `order_service_receipt`.
```xml
<OpticalOrderTemplate>
  <Header>
    <CompanyName>Ótica Renata</CompanyName>
  </Header>
  <Order>
    <Id>0166deca-a05d-44cd-84c7-81724e24ef41</Id>
    <Number>OS-92837</Number>
    <LabName>Laboratório Central</LabName>
    <ExpectedDelivery>2026-06-30T18:00:00Z</ExpectedDelivery>
  </Order>
  <Prescription>
    <FarODSph>-2.50</FarODSph>
    <FarODCyl>-0.75</FarODCyl>
    <FarODAxis>90</FarODAxis>
    <FarOESph>-3.00</FarOESph>
    <FarOECyl>-0.50</FarOECyl>
    <FarOEAxis>180</FarOEAxis>
  </Prescription>
</OpticalOrderTemplate>
```

### 4.6 Installment Booklets (`CarnetTemplate`)
Used for `installment_carnet`.
```xml
<CarnetTemplate>
  <Header>
    <CompanyName>Ótica Renata</CompanyName>
  </Header>
  <Carnet>
    <SaleId>2945fa67-2734-4673-b34f-132ae47f8e8f</SaleId>
    <TotalInstallments>3</TotalInstallments>
  </Carnet>
  <Installments>
    <Installment>
      <Number>1</Number>
      <DueDate>2026-05-05</DueDate>
      <Amount>100.00</Amount>
      <Barcode>34191.79001 01043.513184 91020.150008 7 90000000010000</Barcode>
    </Installment>
  </Installments>
</CarnetTemplate>
```

### 4.7 Cancelation Receipts (`CancellationTemplate`)
Used for `sale_cancellation_receipt`.
```xml
<CancellationTemplate>
  <Header>
    <CompanyName>Ótica Renata</CompanyName>
  </Header>
  <Cancellation>
    <OriginalSaleId>2945fa67-2734-4673-b34f-132ae47f8e8f</OriginalSaleId>
    <CancelledAt>2026-06-25T14:40:00Z</CancelledAt>
    <Reason>Cliente solicitou cancelamento da venda física</Reason>
    <AuthorizedByName>Gerente Admin</AuthorizedByName>
  </Cancellation>
</CancellationTemplate>
```

### 4.8 Contingency Vouchers (`ContingencyTemplate`)
Used for `contingency_receipt`.
```xml
<ContingencyTemplate>
  <Header>
    <CompanyName>Ótica Renata</CompanyName>
  </Header>
  <Contingency>
    <DocumentId>71b7e2ce-b958-4c9e-b69e-762033b1aa24</DocumentId>
    <Status>contingency_pending</Status>
    <Environment>simulated</Environment>
    <Wording>EMITIDO EM CONTINGENCIA SIMULADA - Transmissao Automatica Pendente</Wording>
  </Contingency>
</ContingencyTemplate>
```
