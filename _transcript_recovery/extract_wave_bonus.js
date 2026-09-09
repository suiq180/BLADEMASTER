const fs = require('fs');
const path = 'C:/Users/suiq1/.cursor/projects/e-BLADEMASTER-BLADEMASTER/agent-transcripts/f63170ef-e1ae-4d6f-a31c-030077ab176c/f63170ef-e1ae-4d6f-a31c-030077ab176c.jsonl';
const text = fs.readFileSync(path, 'utf8');
const markers = [
  'void OnGUI',
  'BuildOffersForClearedWave',
  'enum StatOfferKind',
  'public static WaveBonusManager Ensure',
  'NewShuffledFullStatList',
  'TryPickRandomSkillOffer',
  'BuildThreeRandomStats',
  'WaveBonusOffer.Stat',
  'WaveBonusOffer.Skill',
  'autoPickSeconds',
  'legendarySingleSkill',
  'RollThreeOffers',
];
for (const m of markers) {
  let idx = 0;
  let count = 0;
  while ((idx = text.indexOf(m, idx)) >= 0 && count < 2) {
    const start = Math.max(0, idx - 100);
    let chunk = text.slice(start, idx + m.length + 400);
    chunk = chunk.replace(/\\n/g, '\n').replace(/\\"/g, '"').replace(/\\t/g, '\t');
    console.log('\n===', m, 'occurrence', count + 1, '===');
    console.log(chunk.slice(0, 500));
    idx++;
    count++;
  }
}

// dump all new_string from WaveBonusManager StrReplace (full)
const lines = text.split(/\r?\n/);
const news = [];
for (const line of lines) {
  if (!line.includes('WaveBonusManager.cs') || !line.includes('StrReplace')) continue;
  try {
    const obj = JSON.parse(line);
    for (const item of obj.message?.content || []) {
      if (item?.name === 'StrReplace' && (item.input?.path || '').includes('WaveBonusManager')) {
        if (item.input.new_string.length > 200) news.push(item.input.new_string);
      }
    }
  } catch {}
}
fs.writeFileSync('e:/BLADEMASTER/BLADEMASTER/_transcript_recovery/wave_bonus_new_strings.txt', news.join('\n\n=====PATCH=====\n\n'));
console.log('\nWrote', news.length, 'large new strings');
