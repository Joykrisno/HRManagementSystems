(() => {
    const form = document.querySelector('#editor');
    const steps = [...form.querySelectorAll('.steps button')];
    const panes = [...form.querySelectorAll('.pane')];
    const byId = id => document.getElementById(id);
    const bank = byId('bank'), branch = byId('branch'), routing = byId('routing');
    const district = byId('district');
    const save = form.querySelector('[type=submit]');
    const error = byId('editorError');
    let index = 0, ready = false, banks = [];

    function message(text) {
        error.textContent = text;
        error.hidden = !text;
    }

    const file = byId('imageFile');
    const original = byId('portrait').getAttribute('src');
    let preview;
    function displayPhoto(src) {
        for (const img of [byId('portrait'), byId('documentPhoto')]) {
            img.hidden = !src;
            if (src) img.src = src;
            else img.removeAttribute('src');
        }
        byId('undoPhoto').hidden = !preview;
    }
    displayPhoto(original);
    byId('pickDocumentPhoto').onclick = () => file.click();
    byId('undoPhoto').onclick = () => {
        file.value = '';
        file.onchange();
    };
    file.onchange = () => {
        if (preview) URL.revokeObjectURL(preview);
        preview = null;
        const photo = file.files[0];
        if (photo && (photo.size > 2097152 || !/\.(png|jpe?g)$/i.test(photo.name))) {
            file.value = '';
            message('Choose a JPG or PNG up to 2 MB.');
        } else {
            if (photo) preview = URL.createObjectURL(photo);
            message('');
        }
        displayPhoto(preview || original);
    };

    function branches(current = '', filter = '') {
        const selected = banks.find(b => b.name === bank.value);
        if (!filter) {
            district.replaceChildren(new Option('All districts', ''));
            district.disabled = !selected;
            const areas = new Set(selected?.branches.map(b => b.district));
            for (const area of [...areas].sort()) district.add(new Option(area.replaceAll('_', ' '), area));
        }
        branch.replaceChildren(new Option(selected ? 'Select branch' : 'Select bank first', ''));
        branch.disabled = !selected;
        for (const b of selected?.branches ?? []) {
            if (filter && b.district !== filter) continue;
            branch.add(new Option(b.name + ' · ' + b.district.replaceAll('_', ' '), b.routing));
        }
        branch.value = current;
        routing.value = branch.value;
    }

    bank.disabled = true;
    fetch(bank.dataset.src).then(r => r.json()).then(data => {
        banks = data.sort((a,b) => a.name.localeCompare(b.name));
        for (const b of banks) {
            b.branches.sort((x,y) => x.name.localeCompare(y.name));
            bank.add(new Option(b.name, b.name));
        }
        bank.value = bank.dataset.current;
        branches(branch.dataset.current);
        if (bank.value !== bank.dataset.current || routing.value !== branch.dataset.current)
            throw Error();
        bank.disabled = false;
        ready = true;
    }).catch(() => message('Bank directory unavailable. Existing bank selection will be kept.'));
    bank.onchange = () => branches();
    district.onchange = () => branches('', district.value);
    branch.onchange = () => { routing.value = branch.value; };

    function review() {
        const summary = byId('summary');
        summary.replaceChildren();
        for (const pane of panes.slice(0,-1)) {
            const heading = document.createElement('h3');
            heading.textContent = pane.querySelector('h2').textContent;
            summary.append(heading);
            for (const label of pane.querySelectorAll('label')) {
                const field = label.control;
                if (field === district) continue;
                const value = field.type === 'file' ? field.files[0]?.name :
                    field.tagName === 'SELECT' && field.value ? field.selectedOptions[0].text : field.value;
                const item = document.createElement('div');
                const title = document.createElement('small');
                title.textContent = field === file ? 'Photo' : label.firstChild.textContent;
                item.append(title, value || '—');
                summary.append(item);
            }
        }
    }

    function show(i) {
        index = i;
        steps.forEach((button,n) => {
            button.setAttribute('aria-current', n === i ? 'step' : 'false');
            button.classList.toggle('past', n < i);
            panes[n].hidden = n !== i;
        });
        byId('back').disabled = !i;
        byId('next').hidden = i === panes.length - 1;
        if (byId('next').hidden) review();
        if (ready) message('');
        if (form.getBoundingClientRect().top < document.querySelector('.main-header').offsetHeight) form.scrollIntoView();
    }

    function valid(scope) {
        const phone = form.elements.Phone;
        phone.setCustomValidity(!phone.value || /^\+?[0-9](?:[ ()-]*[0-9]){6,14}$/.test(phone.value.trim())
            ? '' : 'Enter a phone number with 7 to 15 digits.');
        const name = form.elements.FullName;
        name.setCustomValidity(name.value.trim() ? '' : 'Enter the employee name.');
        const invalid = scope.querySelector('input:invalid,select:invalid,textarea:invalid');
        if (!invalid) return true;
        show(panes.indexOf(invalid.closest('.pane')));
        invalid.reportValidity();
        return false;
    }

    steps.forEach((button,i) => button.onclick = () => show(i));
    byId('back').onclick = () => show(index - 1);
    byId('next').onclick = () => { if (valid(panes[index])) show(index + 1); };
    form.onsubmit = async e => {
        e.preventDefault();
        if (save.disabled || !valid(form)) return;
        const data = new FormData(form);
        if (!ready) {
            data.set(bank.name, bank.dataset.current);
            data.set(routing.name, branch.dataset.current);
        }
        save.disabled = true;
        try {
            const response = await fetch(form.action, {method:'POST', body:data});
            if (response.ok) return location.assign(form.querySelector('footer a').href);
            if (response.status === 401) message('Session expired. Sign in again.');
            else if ([400,409].includes(response.status)) message((await response.text()).slice(0,220) || 'Check your entries and try again.');
            else message('The employee could not be saved. Check the details and try again.');
        } catch { message('Connection lost. Check the employee list before retrying.'); }
        finally { save.disabled = false; }
    };
    show(0);
})();
