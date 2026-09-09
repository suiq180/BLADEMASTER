const fs = require('fs');
const lines = fs.readFileSync(
  'C:/Users/suiq1/.cursor/projects/e-BLADEMASTER-BLADEMASTER/agent-transcripts/f63170ef-e1ae-4d6f-a31c-030077ab176c/f63170ef-e1ae-4d6f-a31c-030077ab176c.jsonl',
  'utf8'
).split(/\r?\n/);
for (const lineNo of [449, 451, 455, 654]) {
  const obj = JSON.parse(lines[lineNo - 1]);
  for (const item of obj.message?.content || []) {
    if (item?.name === 'StrReplace' && item.input?.path?.includes('WaveBonusManager')) {
      console.log('\n### LINE', lineNo, 'NEW LEN', item.input.new_string.length);
      console.log(item.input.new_string.slice(0, 2000));
      if (item.input.new_string.length > 2000) console.log('...[truncated]');
    }
  }
}
