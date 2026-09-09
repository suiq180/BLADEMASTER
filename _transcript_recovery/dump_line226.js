const fs = require('fs');
const line = fs.readFileSync(
  'C:/Users/suiq1/.cursor/projects/e-BLADEMASTER-BLADEMASTER/agent-transcripts/f63170ef-e1ae-4d6f-a31c-030077ab176c/f63170ef-e1ae-4d6f-a31c-030077ab176c.jsonl',
  'utf8'
).split(/\r?\n/)[225];
const obj = JSON.parse(line);
const out = [];
for (const item of obj.message?.content || []) {
  if (item?.name === 'StrReplace' && item.input?.path?.includes('WaveBonusManager')) {
    out.push('=== OLD (' + item.input.old_string.length + ') ===\n' + item.input.old_string);
    out.push('=== NEW (' + item.input.new_string.length + ') ===\n' + item.input.new_string);
  }
}
fs.writeFileSync('e:/BLADEMASTER/BLADEMASTER/_transcript_recovery/line226_patches.txt', out.join('\n\n'));
console.log('written', out.length / 2, 'patches');
