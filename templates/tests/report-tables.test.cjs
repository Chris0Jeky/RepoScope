const { test } = require('node:test');
const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const { join } = require('node:path');
const vm = require('node:vm');

const source = readFileSync(join(__dirname, '../report-template/assets/js/main.js'), 'utf8');
function harness() {
    const tables = new Map();
    const node = (tag) => ({
        tag, children: [], style: {},
        appendChild(child) { this.children.push(child); },
        replaceChildren(...children) {
            this.children = children.flatMap(child => child.tag === 'fragment' ? child.children : [child]);
        }
    });
    const context = vm.createContext({ document: {
        addEventListener() {},
        createElement: node,
        createDocumentFragment: () => node('fragment'),
        querySelector(selector) {
            if (!tables.has(selector)) tables.set(selector, node('tbody'));
            return tables.get(selector);
        }
    }});
    vm.runInContext(source, context);
    return { context, tables };
}

test('author and directory rows retain ordering, cell classes and percentages', () => {
    const { context, tables } = harness();
    context.renderAuthorsTable([{authorName:'AA', authorEmail:'aa@example.test', commitCount:1}], 3);
    const [author] = tables.get('#authors-table tbody').children;
    assert.deepEqual(author.children.map(c => c.textContent), ['AA','aa@example.test','1','33.3%']);
    assert.deepEqual(author.children.map(c => c.className || ''), ['','','number','number percentage']);
    const data = [{directoryPath:'b',commitCount:2},{directoryPath:'a',commitCount:1}];
    context.renderDirectoriesTable(data, 3);
    const body = tables.get('#directories-table tbody');
    assert.deepEqual(body.children.map(r => r.children.map(c => c.textContent)), [['b','2','66.7%'],['a','1','33.3%']]);
    context.renderDirectoriesTable([], 3);
    assert.deepEqual(body.children, []);
});

test('large author and directory collections do not become positional DOM arguments', () => {
    const count = 150000;
    for (const [render, table] of [['renderAuthorsTable','authors'],['renderDirectoriesTable','directories']]) {
        const { context, tables } = harness();
        // Keep this a row assembly regression, without allocating a million fake cells.
        context.row = cells => cells[0][0];
        const rows = Array.from({length: count}, (_, i) => ({authorName: 'a'+i, directoryPath:'d'+i, commitCount:1}));
        context[render](rows, count);
        const result = tables.get('#'+table+'-table tbody').children;
        assert.equal(result.length, count);
        const prefix = table === 'authors' ? 'a' : 'd';
        assert.equal(result[0], prefix+'0');
        assert.equal(result.at(-1), prefix+(count-1));
    }
});
