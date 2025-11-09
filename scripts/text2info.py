import struct
from pathlib import Path
import argparse
import io
import csv

def _parse_meta_hex(s: str) -> bytes:
    s = s.strip()
    if not s:
        return b"\x00" * 12
    s = s.replace(" ", "")
    b = bytes.fromhex(s)
    if len(b) > 12:
        return b[:12]
    return b.ljust(12, b"\x00")

def pack_info_file(filepath: Path):
    if not filepath.exists():
        print(f"Error: File not found at '{filepath}'")
        return

    if not filepath.name.lower().endswith('.csv'):
        print("Error: Input file must have a .csv extension.")
        return

    output_path = filepath.with_suffix('')
    file_type = "speech" if "speech" in output_path.name.lower() else "ui"
    print(f"Packing '{filepath.name}' -> '{output_path.name}' (Type: {file_type})")

    try:
        entries = []
        with open(filepath, 'r', encoding='utf-8', newline='') as f:
            reader = csv.reader(f)
            rows = list(reader)

        if not rows:
            print("Error: CSV is empty.")
            return

        header = [c.strip().lower() for c in rows[0]]
        has_header = False

        if file_type == "speech":
            if len(header) == 4 and \
               "id" in header and "text" in header:
                has_header = True
        else:
            if len(header) == 2 and \
               "id" in header and "text" in header:
                has_header = True

        data_rows = rows[1:] if has_header else rows

        for i, row in enumerate(data_rows, start=1 if has_header else 1):
            if not row or all((c is None or str(c).strip() == "") for c in row):
                continue

            if file_type == "speech":
                if len(row) != 4:
                    raise ValueError(f"Line {i+1 if has_header else i}: Expected 4 columns, found {len(row)}")
                meta1_hex, meta2_hex, id_val, text_val = [c or "" for c in row]
                entries.append({
                    "meta1": meta1_hex,
                    "meta2": meta2_hex,
                    "id": id_val,
                    "text": text_val,
                })
            else:
                if len(row) != 2:
                    raise ValueError(f"Line {i+1 if has_header else i}: Expected 2 columns, found {len(row)}")
                id_val, text_val = [c or "" for c in row]
                entries.append({
                    "id": id_val,
                    "text": text_val,
                })

        count = len(entries)
        if count == 0:
            print("Error: No valid entries found in CSV.")
            return

        print(f"Found {count} entries to pack.")

        string_table_buffer = io.BytesIO()
        current_str_offset = 0

        for entry in entries:
            id_bytes = entry['id'].encode('cp1251', errors='ignore') + b'\x00'
            text_bytes = entry['text'].encode('cp1251', errors='ignore') + b'\x00'

            entry['id_rel_offset'] = current_str_offset
            string_table_buffer.write(id_bytes)
            current_str_offset += len(id_bytes)

            entry['text_rel_offset'] = current_str_offset
            string_table_buffer.write(text_bytes)
            current_str_offset += len(text_bytes)

        offset_entry_size = 32 if file_type == "speech" else 8
        string_table_start_pos = 4 + (count * offset_entry_size)

        with open(output_path, 'wb') as f:
            f.write(struct.pack('<I', count))

            for i, entry in enumerate(entries):
                id_abs_pos = string_table_start_pos + entry['id_rel_offset']
                text_abs_pos = string_table_start_pos + entry['text_rel_offset']

                if file_type == "speech":
                    offset_entry_pos = 4 + i * 32

                    id_offset_val = id_abs_pos - (offset_entry_pos + 24)
                    text_offset_val = text_abs_pos - (offset_entry_pos + 28)

                    meta1_bytes = _parse_meta_hex(entry['meta1'])
                    meta2_bytes = _parse_meta_hex(entry['meta2'])

                    f.write(meta1_bytes + meta2_bytes)
                    f.write(struct.pack('<I', id_offset_val))
                    f.write(struct.pack('<I', text_offset_val))
                else:
                    offset_entry_pos = 4 + i * 8

                    id_offset_val = id_abs_pos - (offset_entry_pos + 0)
                    text_offset_val = text_abs_pos - (offset_entry_pos + 4)

                    f.write(struct.pack('<I', id_offset_val))
                    f.write(struct.pack('<I', text_offset_val))

            # string table
            f.write(string_table_buffer.getvalue())

        print(f"Packing complete. Output saved to '{output_path}'")

    except Exception as e:
        print(f"An error occurred during packing: {e}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(
        description="Packages CSV files into uitext.info and speech.info binaries for Full Throttle Remastered PC."
    )
    parser.add_argument("filepath", help="Path to the .csv file to package.")
    args = parser.parse_args()

    pack_info_file(Path(args.filepath))
