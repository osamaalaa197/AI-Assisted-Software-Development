// shared/ui Field (design-system catalogue, ui-spec §13): label, required marker, error linked and announced.
// Part of TC-070 (usable fields on mobile; the 44 px height is in field.css and checked in the E2E of T-05).
import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { Field } from '../../shared/ui/Field';

describe('Field', () => {
  it('TC070_part_field_has_a_label_and_marks_required', () => {
    render(<Field label="Asset name" required counter="0 / 100" />);
    const input = screen.getByRole('textbox', { name: /Asset name/ });
    expect(input).toBeRequired();
    expect(input).not.toHaveAttribute('aria-invalid');
  });

  it('TC070_part_field_error_is_linked_with_aria_describedby', () => {
    render(<Field label="Asset name" error="This field is required" help="Up to 100 characters" />);
    const input = screen.getByRole('textbox', { name: 'Asset name' });
    expect(input).toHaveAttribute('aria-invalid', 'true');
    expect(input).toHaveAccessibleDescription('Up to 100 characters This field is required');
  });
});
