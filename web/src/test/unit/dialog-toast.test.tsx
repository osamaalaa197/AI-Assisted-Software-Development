// shared/ui Dialog and Toast (design-system catalogue; ui-spec §4, §13; T-07 Q2): parts of TC-071 (Enter runs the
// main action, focus returns after closing) and TC-065 (messages are text, never HTML).
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { initI18n } from '../../shared/lib/i18n';
import { Dialog } from '../../shared/ui/Dialog';
import { Toast, TOAST_MS, toastOf } from '../../shared/ui/Toast';

initI18n('en');

function Host({ onSubmit = () => {} }: { onSubmit?: () => void }) {
  const [open, setOpen] = useState(false);
  return (
    <main>
      <h1 tabIndex={-1}>Users</h1>
      <button type="button" onClick={() => setOpen(true)}>Edit: Noura</button>
      {open ? (
        <Dialog title="Edit user" submitLabel="Save" onSubmit={() => { onSubmit(); setOpen(false); }} onClose={() => setOpen(false)}>
          <label htmlFor="n">Full name</label>
          <input id="n" />
        </Dialog>
      ) : null}
    </main>
  );
}

describe('Dialog', () => {
  it('TC071_part_dialog_moves_focus_to_its_first_field_and_is_named_by_its_title', async () => {
    const user = userEvent.setup();
    render(<Host />);

    await user.click(screen.getByRole('button', { name: 'Edit: Noura' }));

    expect(screen.getByRole('dialog', { name: 'Edit user' })).toBeInTheDocument();
    expect(screen.getByLabelText('Full name')).toHaveFocus();
  });

  it('TC071_part_enter_in_a_field_runs_the_primary_action_and_focus_returns_to_the_opener', async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    render(<Host onSubmit={onSubmit} />);
    await user.click(screen.getByRole('button', { name: 'Edit: Noura' }));

    await user.type(screen.getByLabelText('Full name'), 'Noura{Enter}');

    expect(onSubmit).toHaveBeenCalledOnce();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    await waitFor(() => expect(screen.getByRole('button', { name: 'Edit: Noura' })).toHaveFocus());
  });

  it('TC071_part_cancel_and_escape_close_without_the_primary_action', async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    render(<Host onSubmit={onSubmit} />);
    await user.click(screen.getByRole('button', { name: 'Edit: Noura' }));

    await user.click(screen.getByRole('button', { name: 'Cancel' }));
    await user.click(screen.getByRole('button', { name: 'Edit: Noura' }));
    fireEvent(screen.getByRole('dialog'), new Event('cancel', { cancelable: true })); // what the browser fires on Esc

    expect(onSubmit).not.toHaveBeenCalled();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('TC071_part_busy_dialog_does_not_submit_twice', async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    render(<Dialog title="Edit user" submitLabel="Save" busy onSubmit={onSubmit} onClose={() => {}}><input aria-label="x" /></Dialog>);

    await user.type(screen.getByLabelText('x'), '{Enter}');

    expect(screen.getByRole('button', { name: 'Save' })).toBeDisabled();
    expect(onSubmit).not.toHaveBeenCalled();
  });
});

describe('Toast', () => {
  it('TC065_part_toast_shows_the_message_as_text_in_a_status_region_and_hides_after_4_seconds', () => {
    vi.useFakeTimers();
    try {
      const onDone = vi.fn();
      render(<Toast message={toastOf('<img src=x onerror=alert(1)>')} onDone={onDone} />);

      expect(screen.getByRole('status')).toHaveTextContent('<img src=x onerror=alert(1)>');
      expect(document.querySelector('.toast img')).toBeNull();
      act(() => vi.advanceTimersByTime(TOAST_MS));
      expect(onDone).toHaveBeenCalledOnce();
    } finally {
      vi.useRealTimers();
    }
  });
});
