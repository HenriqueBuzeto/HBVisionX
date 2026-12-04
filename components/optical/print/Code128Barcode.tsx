import React from "react";

// Tabela de padrões Code 128 (Subconjunto B)
// Cada padrão possui 6 elementos (larguras de barras e espaços alternados)
const CODE128_PATTERNS: Record<number, string> = {
  0: "212222", 1: "222122", 2: "222221", 3: "121223", 4: "121322",
  5: "131222", 6: "122213", 7: "122312", 8: "132212", 9: "221213",
  10: "221312", 11: "231212", 12: "112232", 13: "122132", 14: "122231",
  15: "113222", 16: "123122", 17: "123221", 18: "223211", 19: "221132",
  20: "221231", 21: "213212", 22: "223112", 23: "312131", 24: "311222",
  25: "321122", 26: "321221", 27: "312212", 28: "322112", 29: "322211",
  30: "212123", 31: "212321", 32: "232121", 33: "111323", 34: "131123",
  35: "131321", 36: "112313", 37: "132113", 38: "132311", 39: "211313",
  40: "231113", 41: "231311", 42: "112133", 43: "112331", 44: "132131",
  45: "113123", 46: "113321", 47: "133121", 48: "313121", 49: "211331",
  50: "231131", 51: "213113", 52: "213311", 53: "213131", 54: "311123",
  55: "311321", 56: "331121", 57: "312113", 58: "312311", 59: "332111",
  60: "314111", 61: "221411", 62: "431111", 63: "111224", 64: "111422",
  65: "121124", 66: "121421", 67: "141122", 68: "141221", 69: "112214",
  70: "112412", 71: "122114", 72: "122411", 73: "142112", 74: "142211",
  75: "241211", 76: "221114", 77: "413111", 78: "241112", 79: "134111",
  80: "111242", 81: "121142", 82: "121241", 83: "114212", 84: "124112",
  85: "124211", 86: "411212", 87: "421112", 88: "421211", 89: "212141",
  90: "214121", 91: "412121", 92: "111143", 93: "111341", 94: "131141",
  95: "114113", 96: "114311", 97: "411113", 98: "411311", 99: "113141",
  100: "114131", 101: "311141", 102: "411131",
  104: "211412", // START B
  106: "2331112" // STOP (7 elementos)
};

export interface Code128BarcodeProps {
  value: string;
  height?: number;
  barWidth?: number;
  className?: string;
  showText?: boolean;
}

export const Code128Barcode: React.FC<Code128BarcodeProps> = ({
  value,
  height = 50,
  barWidth = 2,
  className = "",
  showText = true,
}) => {
  // Limpar texto de entrada (remover caracteres fora do conjunto ASCII imprimível)
  const safeText = value.replace(/[^\x20-\x7E]/g, "");

  // Converter para valores Code 128B
  const codes: number[] = [104]; // Start B
  let checkSum = 104;

  for (let i = 0; i < safeText.length; i++) {
    const code = safeText.charCodeAt(i) - 32;
    codes.push(code);
    checkSum += code * (i + 1);
  }

  const checkDigit = checkSum % 103;
  codes.push(checkDigit);
  codes.push(106); // Stop

  // Converter códigos em padrão de barras e espaços
  let pattern = "";
  for (const c of codes) {
    pattern += CODE128_PATTERNS[c] || "";
  }

  // Calcular largura total do SVG
  let totalModules = 0;
  for (let i = 0; i < pattern.length; i++) {
    totalModules += parseInt(pattern[i], 10);
  }

  // Quiet zones (10 módulos em cada lado)
  const quietZone = 10;
  const svgWidth = (totalModules + quietZone * 2) * barWidth;

  // Gerar retângulos pretos
  const rects: React.ReactNode[] = [];
  let currentX = quietZone * barWidth;
  let isBar = true;

  for (let i = 0; i < pattern.length; i++) {
    const width = parseInt(pattern[i], 10) * barWidth;
    if (isBar) {
      rects.push(
        <rect
          key={i}
          x={currentX}
          y={0}
          width={width}
          height={height}
          fill="currentColor"
        />
      );
    }
    currentX += width;
    isBar = !isBar;
  }

  return (
    <div className={`inline-flex flex-col items-center select-none ${className}`}>
      <svg
        width={svgWidth}
        height={height}
        viewBox={`0 0 ${svgWidth} ${height}`}
        className="text-black"
        shapeRendering="crispEdges"
      >
        {rects}
      </svg>
      {showText && (
        <span className="font-mono text-xs tracking-widest text-black font-semibold mt-1">
          {safeText}
        </span>
      )}
    </div>
  );
};
