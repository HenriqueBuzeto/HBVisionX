import { OSFormValues } from "./schemas/osSchema";

export function mapDetailToForm(os: any): OSFormValues {
  if (!os) return {} as OSFormValues;
  
  return {
    customerId: os.customer?.id || "",
    sellerProfileId: os.seller?.id || null,
    expectedDeliveryAt: os.expectedDeliveryAt || null,
    quoteId: os.quoteId || null,
    saleId: os.saleId || null,
    prescription: os.prescription ? {
      prescriptionDate: os.prescription.prescriptionDate,
      expiryDate: os.prescription.expiryDate,
      prescriberName: os.prescription.prescriberName,
      prescriberRegistration: os.prescription.prescriberRegistration,
      notes: os.prescription.notes || "",
      sourcePrescriptionId: os.prescription.sourcePrescriptionId || null,
      rightEye: os.prescription.rightEye ? {
        sphere: os.prescription.rightEye.sphere,
        cylinder: os.prescription.rightEye.cylinder,
        axis: os.prescription.rightEye.axis,
        addition: os.prescription.rightEye.addition,
        prismHorizontal: os.prescription.rightEye.prismHorizontal,
        prismHorizontalBase: os.prescription.rightEye.prismHorizontalBase,
        prismVertical: os.prescription.rightEye.prismVertical,
        prismVerticalBase: os.prescription.rightEye.prismVerticalBase,
      } : null,
      leftEye: os.prescription.leftEye ? {
        sphere: os.prescription.leftEye.sphere,
        cylinder: os.prescription.leftEye.cylinder,
        axis: os.prescription.leftEye.axis,
        addition: os.prescription.leftEye.addition,
        prismHorizontal: os.prescription.leftEye.prismHorizontal,
        prismHorizontalBase: os.prescription.leftEye.prismHorizontalBase,
        prismVertical: os.prescription.leftEye.prismVertical,
        prismVerticalBase: os.prescription.leftEye.prismVerticalBase,
      } : null,
    } : null,
    measurements: os.measurements ? {
      dnpRight: os.measurements.dnpRight,
      dnpLeft: os.measurements.dnpLeft,
      rightHeight: os.measurements.rightHeight,
      leftHeight: os.measurements.leftHeight,
      binocularPd: os.measurements.binocularPd,
      nearPd: os.measurements.nearPd,
    } : null,
    frame: os.frame ? {
      source: os.frame.source || "CUSTOMER_OWNED",
      productId: os.frame.productId || null,
      productVariantId: os.frame.productVariantId || null,
      brand: os.frame.brand || "",
      model: os.frame.model || "",
      reference: os.frame.reference || "",
      sku: os.frame.sku || "",
      color: os.frame.color || "",
      material: os.frame.material || "",
      shape: os.frame.shape || "",
      measureA: os.frame.measureA || 0,
      measureB: os.frame.measureB || 0,
      dbl: os.frame.dbl || 0,
      ed: os.frame.ed || 0,
      templeLength: os.frame.templeLength || 0,
    } : null,
    lenses: os.lenses ? os.lenses.map((l: any) => ({
      eye: l.eye,
      productId: l.productId || null,
      productVariantId: l.productVariantId || null,
      manufacturer: l.manufacturer || "",
      line: l.line || "",
      design: l.design || "",
      visionType: l.visionType || "",
      material: l.material || "",
      refractiveIndex: l.refractiveIndex || "",
      treatment: l.treatment || "",
      photochromic: !!l.photochromic,
      photochromicTechnology: l.photochromicTechnology || "",
      polarized: !!l.polarized,
      color: l.color || "",
      diameter: l.diameter || 0,
      notes: l.notes || "",
    })) : [],
  };
}

export function mapFormToCreate(data: OSFormValues): any {
  // Strip empty fields or format dates if necessary
  return { ...data };
}

export function mapFormToUpdate(version: string, data: OSFormValues): any {
  return { version, ...data };
}
