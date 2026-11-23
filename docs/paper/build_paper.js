// 2026 추계 GGC 전시 원고 (BLADEMASTER) — 양식 규격: 190x260mm, 2단
// 사용: node docs/paper/build_paper.js  (docx 패키지 필요)
const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, ImageRun, Table, TableRow, TableCell,
  AlignmentType, WidthType, BorderStyle, ShadingType, SectionType, Header, Footer,
  PageNumber, TabStopType,
} = require("docx");

const DIR = __dirname;
const IMG = (n) => fs.readFileSync(path.join(DIR, "img", n));
const mm = (v) => Math.round(v * 56.7); // mm -> DXA

// 한글 양식 글꼴(윤고딕120/한양신명조) 대신 Word 기본 한글 글꼴 사용 — HWP로 옮길 때 바꿔 주면 됨
const SANS = "맑은 고딕";
const SERIF = "바탕";
const TITLE = "콤보 낙인 시스템으로 조작 숙련도를 성장에 연결한 2D 액션 로그라이트 'BLADEMASTER' 개발";
const COL_W_PX = 272; // 단 폭 72mm @96dpi
const FIG_W_PX = 236; // 본문 그림은 단 폭의 약 87%

const run = (text, o = {}) => new TextRun({ text, font: o.font || SERIF, size: o.size || 17, bold: o.bold, color: o.color });

function body(text, o = {}) {
  return new Paragraph({
    alignment: AlignmentType.JUSTIFIED,
    indent: o.noIndent ? undefined : { firstLine: mm(3) },
    spacing: { line: 264, before: 0, after: o.after ?? 20 },
    children: Array.isArray(text) ? text : [run(text)],
  });
}

// "가. 제목: 내용" 형식의 소항목
function item(label, text) {
  return body([run(label + " ", { font: SANS, bold: true }), run(text)], { noIndent: true });
}

function heading(text) {
  return new Paragraph({
    alignment: AlignmentType.CENTER,
    keepNext: true,
    spacing: { before: 140, after: 60 },
    children: [run(text, { font: SANS, size: 21, bold: true })],
  });
}

function sub(text) {
  return new Paragraph({
    keepNext: true,
    spacing: { before: 60, after: 20 },
    children: [run(text, { font: SANS, size: 18, bold: true })],
  });
}

function figure(file, w, h, num, caption) {
  return [
    new Paragraph({
      alignment: AlignmentType.CENTER,
      keepNext: true,
      spacing: { before: 60, after: 0 },
      children: [new ImageRun({ type: "png", data: IMG(file), transformation: { width: w, height: h } })],
    }),
    new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { line: 264, after: 60 },
      children: [run(`[그림 ${num}] `, { font: SANS, size: 17, bold: true }), run(caption, { size: 17 })],
    }),
  ];
}

function comboTable() {
  const widths = [mm(20), mm(16), mm(22), mm(14)];
  const border = { style: BorderStyle.SINGLE, size: 4, color: "000000" };
  const none = { style: BorderStyle.NONE, size: 0, color: "FFFFFF" };
  const rows = [
    ["낙인 조합", "반응", "유형", "피해 배율"],
    ["베기+관통", "파열", "범위 폭발", "0.6"],
    ["베기+충격", "연쇄베기", "단일 처형", "0.8"],
    ["베기+분쇄", "출혈폭발", "단일 처형", "1.0"],
    ["관통+충격", "관통충격", "범위 폭발", "0.65"],
    ["관통+분쇄", "검기연쇄", "주변 2명 연쇄", "0.5"],
    ["충격+분쇄", "완전붕괴", "단일 처형", "0.9"],
  ];
  return new Table({
    width: { size: widths.reduce((a, b) => a + b), type: WidthType.DXA },
    columnWidths: widths,
    alignment: AlignmentType.CENTER,
    rows: rows.map((r, i) => new TableRow({
      children: r.map((c, j) => new TableCell({
        width: { size: widths[j], type: WidthType.DXA },
        shading: i === 0 ? { type: ShadingType.CLEAR, fill: "E7E6E6", color: "auto" } : undefined,
        margins: { top: 20, bottom: 20, left: 60, right: 60 },
        borders: {
          top: i <= 1 ? border : none,
          bottom: i === 0 || i === rows.length - 1 ? border : none,
          left: none, right: none,
        },
        children: [new Paragraph({
          alignment: AlignmentType.CENTER,
          children: [run(c, { font: i === 0 ? SANS : SERIF, size: 15, bold: i === 0 })],
          spacing: { after: 0 },
        })],
      })),
    })),
  });
}

function tableCaption(num, caption) {
  return new Paragraph({
    alignment: AlignmentType.CENTER,
    keepNext: true,
    spacing: { before: 80, after: 40 },
    children: [run(`[표 ${num}] `, { font: SANS, size: 17, bold: true }), run(caption, { size: 17 })],
  });
}

// 머리말·꼬리말: 짝수 쪽 머리말에 논문 제목, 꼬리말에 논문집 이름+쪽 번호
const headerFooter = {
  headers: {
    default: new Header({ children: [new Paragraph({ children: [] })] }),
    even: new Header({
      children: [new Paragraph({
        border: { bottom: { style: BorderStyle.SINGLE, size: 4, color: "000000", space: 2 } },
        children: [
          new TextRun({ children: [PageNumber.CURRENT], font: SANS, size: 16, bold: true }),
          run(" ❙ " + TITLE, { font: SANS, size: 15 }),
        ],
      })],
    }),
  },
  footers: {
    default: new Footer({
      children: [new Paragraph({
        alignment: AlignmentType.RIGHT,
        border: { top: { style: BorderStyle.SINGLE, size: 4, color: "000000", space: 2 } },
        children: [
          run("2026년 한국게임학회 추계 학술발표대회 논문집 ❙ ", { font: SANS, size: 15 }),
          new TextRun({ children: [PageNumber.CURRENT], font: SANS, size: 16, bold: true }),
        ],
      })],
    }),
    even: new Footer({ children: [new Paragraph({ children: [] })] }),
  },
};

const page = {
  size: { width: mm(190), height: mm(260) },
  // HWP의 위쪽 15 + 머리말 20, 아래쪽 16 + 꼬리말 8 을 Word 여백으로 환산
  margin: { top: mm(35), bottom: mm(24), left: mm(20), right: mm(20), header: mm(15), footer: mm(16) },
};

// ───────── 제목·저자·요약 (1단) ─────────
const front = [
  new Paragraph({
    alignment: AlignmentType.CENTER,
    spacing: { after: 120, line: 300 },
    children: [run(TITLE, { font: SANS, size: 28, bold: true })],
  }),
  new Paragraph({
    alignment: AlignmentType.CENTER,
    spacing: { after: 40 },
    children: [run("서동건, 김민철*", { size: 19 })],
  }),
  new Paragraph({
    alignment: AlignmentType.CENTER,
    spacing: { after: 160 },
    children: [run("서일대학교 AI게임융합학과", { size: 19 })],
  }),
  new Paragraph({
    alignment: AlignmentType.CENTER,
    spacing: { after: 100 },
    children: [run("요  약", { font: SANS, size: 19, bold: true })],
  }),
  new Paragraph({
    alignment: AlignmentType.JUSTIFIED,
    indent: { left: mm(8), right: mm(8) },
    spacing: { line: 264, after: 160 },
    children: [run(
      "BLADEMASTER는 Unity 6로 개발한 PC용 2D 횡스크롤 액션 로그라이트로, 한 판 8~12분 안에 빠르게 강해져 " +
      "많은 적을 한 번에 베어 내는 쾌감을 목표로 한다. 플레이어는 세 개의 스테이지에서 웨이브와 보스를 돌파하며 " +
      "레벨업마다 스탯·스킬 보상 중 하나를 고르고, 네 가지 스킬의 낙인을 서로 이어 맞혀 여섯 종의 콤보 반응을 일으킨다. " +
      "같은 스탯을 다시 고르면 효과가 겹치는 스택 증폭과 9단계 체험형 튜토리얼로 빌드 선택의 깊이와 낮은 진입 장벽을 함께 갖추었다. " +
      "자동 공격 중심의 기존 로그라이트와 달리 손으로 하는 실력이 성장 결과를 바꾸는 구조를 제시하며, " +
      "표 기반으로 전투 반응을 늘리는 방식은 소규모 개발에서 전투 다양성을 확보하는 사례로 활용될 수 있다.",
      { size: 17 })],
  }),
];

// ───────── 본문 (2단) ─────────
const main = [
  heading("1. 기획 의도"),
  sub("1.1 개발 배경 및 목적"),
  body("짧은 플레이 시간과 빠른 성장을 내세운 로그라이트 장르가 큰 인기를 얻었지만, 상당수는 공격이 자동으로 이루어져 " +
    "플레이의 중심이 성장 선택에만 머문다. 본 작품은 빠른 성장의 쾌감은 유지하면서, 플레이어가 직접 조작하는 손맛과 " +
    "순간의 판단이 결과를 바꾸는 액션 로그라이트를 만들고자 기획하였다."),
  sub("1.2 작품 개요"),
  body("장르는 2D 횡스크롤 액션 로그라이트, 플랫폼은 PC(Windows)이며 Steam 출시를 준비하고 있다. 짧은 시간에 몰입할 수 " +
    "있는 액션 게임을 즐기는 이용자를 대상으로 한다. 플레이어는 스테이지를 골라 8개 웨이브와 보스를 돌파하고, 적을 처치해 " +
    "얻은 경험치로 레벨업하며 스탯과 스킬을 골라 한 판의 빌드를 완성한다[그림 1]."),
  ...figure("fig1_keyart.png", COL_W_PX, Math.round(COL_W_PX * 1080 / 1920), 1, "BLADEMASTER 대표 이미지"),
  sub("1.3 차별점"),
  body("첫째, 스킬 네 개의 낙인을 어떤 순서로 이어 맞히느냐에 따라 여섯 가지 반응이 터지는 콤보 낙인 시스템으로, 스킬을 " +
    "쿨타임마다 누르는 것이 아니라 연결 순서가 곧 실력이 된다. 둘째, 이미 가진 스탯을 다시 고르면 효과가 겹치고 버리면 " +
    "초기화되는 스택 증폭으로 '한 스탯에 몰아줄지, 언제 갈아탈지'라는 선택을 만든다."),

  heading("2. 게임 설계 및 구현"),
  sub("2.1 핵심 메커니즘"),
  item("가. 콤보 낙인:", "모든 스킬 피해는 하나의 피해 처리 경로를 지나며 스킬별 낙인 태그(Q 베기, W 관통, E 충격, R 분쇄)를 " +
    "함께 전달한다. 적은 마지막으로 받은 낙인을 기억하고, 다른 태그로 맞으면 두 태그를 정렬한 쌍을 키로 조합 표에서 반응을 " +
    "찾아 실행한다. 반응은 이름, 유형, 피해 배율, 범위로 정의되며[표 1], 새 반응은 표에 한 줄을 추가하는 것으로 확장된다."),
  tableCaption(1, "콤보 낙인 반응 조합"),
  comboTable(),
  item("나. 성장과 스택 증폭:", "초기에는 웨이브를 깰 때마다 보상을 주었으나, 플레이 테스트에서 전투 중 성장감이 부족하다고 " +
    "판단해 처치 경험치 기반 레벨업으로 바꾸었다. 레벨업하면 시간이 멈추고 스탯 9종과 스킬 해금 중 세 개가 제시된다. 고른 " +
    "스탯은 5칸 인벤토리에 들어가며, 칸마다 중첩 횟수를 저장해 같은 스탯을 고르면 효과를 한 번 더 적용하고, 교체로 버리면 " +
    "중첩 횟수만큼 효과를 되돌린다[그림 2]."),
  ...figure("fig3_levelup_stack_crop.png", FIG_W_PX, Math.round(FIG_W_PX * 630 / 1000), 2, "레벨업 보상 3택과 스탯 중첩(x1→x2) 표시"),
  sub("2.2 레벨 디자인"),
  body("스테이지는 무너진 성벽(입문), 어둠의 삼림(보통), 사신의 숲(어려움) 세 개이며, 각각 8개 웨이브와 고유 보스로 " +
    "구성된다[그림 3]. 화면에 표시된 목표 수만큼 적을 처치하면 다음 웨이브로 넘어가고, 후반부에 정예 웨이브를 두어 보스전 " +
    "직전의 긴장을 높였다. 적은 근접, 돌진, 비행 원거리 등 서로 다른 AI로 움직여 위치 선정을 요구하며, 보스는 체력이 절반 " +
    "아래로 떨어지면 분노해 부하를 소환한다[그림 4]. 처음 실행하면 이동부터 보스 열화판(체력·공격력 1/3)까지 9단계 " +
    "체험형 튜토리얼을 거쳐 스테이지 선택으로 이어진다."),
  ...figure("fig2_stageselect.png", FIG_W_PX, Math.round(FIG_W_PX * 1080 / 1920), 3, "스테이지 선택 화면과 보상 미리보기"),
  ...figure("fig4_boss_crop.png", FIG_W_PX, Math.round(FIG_W_PX * 500 / 900), 4, "어둠의 삼림 보스의 분노와 부하 소환"),
  sub("2.3 기술 구현"),
  body("Unity 6(6000.4)의 URP 2D와 C#으로 개발하였다. 조작감을 위해 평타 중에도 기본 속도의 55%로 이동할 수 있게 하고, " +
    "평타 입력을 0.15초 동안 기억했다가 모션이 끝나는 즉시 다음 공격으로 잇는 입력 버퍼를 두었다. 타격감은 히트스톱, " +
    "히트 플래시, 잔상으로 보강하였다. 보상 선택과 인벤토리 화면은 런타임에 생성하는 uGUI로 구현하였고, 웨이브 구성과 " +
    "전투 수치는 별도 데이터 클래스로 분리해 코드 흐름을 건드리지 않고 조정할 수 있게 하였다."),

  heading("3. 시연 결과 및 기대효과"),
  sub("3.1 최종 시연"),
  body("타이틀, 튜토리얼, 스테이지 선택, 8개 웨이브와 보스, 결과 화면까지 한 판이 처음부터 끝까지 동작한다. 일시정지와 " +
    "볼륨 설정, 처치 수와 레벨을 보여 주는 결과 화면을 갖추었으며, 처음 접하는 관람객도 화면 안내만으로 조작을 익힐 수 있도록 " +
    "튜토리얼을 구성하였다."),
  sub("3.2 기대효과"),
  body("자동 공격 중심의 로그라이트에 조작 숙련도와 빌드 선택을 결합한 설계 사례를 제시한다. 또한 태그 조합 표로 전투 반응을 " +
    "늘리는 구조는 소규모 팀이 적은 비용으로 전투의 다양성을 확보하는 방법으로 활용될 수 있다."),
  sub("3.3 향후 계획"),
  body("보스 2페이즈 패턴, 스탯 중첩 상한 등 밸런스 조정, 강화 연출 개선을 거쳐 Steam 정식 출시를 목표로 한다."),
];

const doc = new Document({
  evenAndOddHeaderAndFooters: true,
  styles: { default: { document: { run: { font: SERIF, size: 17 } } } },
  sections: [
    { properties: { page }, ...headerFooter, children: front },
    {
      properties: { page, type: SectionType.CONTINUOUS, column: { count: 2, space: mm(6) } },
      ...headerFooter,
      children: main,
    },
  ],
});

Packer.toBuffer(doc).then((buf) => {
  const out = path.join(DIR, "BLADEMASTER_GGC_원고_초안.docx");
  fs.writeFileSync(out, buf);
  console.log(out);
});
