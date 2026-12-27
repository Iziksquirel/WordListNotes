; Word List Notes: own names and descriptions in the Chaos Gate's Word List.
; Assembled by build.py into WordListNotes/WordListCode.cs. The plugin fills in the table at the end. All game addresses are for
; client 0.1.825a. The blocks only look things up, draw and note buttons down; what is on a page is decided by the plugin.
bits 64
default rel
; --- the notes, shared with the plugin (WordListNotes/WordList.cs) ---
N_OPEN    equ 0x00                      ; 1 while the editor is open
N_SOUND   equ 0x04                      ; a menu sound that the plugin asks for
N_PRESSES equ 0x08                      ; how many button presses were noted
N_BEAT    equ 0x0C                      ; goes up with every frame of the Chaos Gate's menu
N_QUEUE   equ 0x10                      ; the last 16 presses: buttons, and with repeats in the upper half
N_PAGE    equ 0x50                      ; the editor's page, or 0
N_BOOK    equ 0x58                      ; the names, or 0: count, then from +8 on 28h bytes each: phrase (10h), name length, name, page
N_HINT    equ 0x60                      ; the page for a phrase that is not in the book, or 0
N_KEY     equ 0x68                      ; the phrase being edited: three words and the server
; --- the menu ---
LISTCAP   equ 0x2698                    ; -1 while the lists are not there
LIST      equ 0x26A0                    ; the saved phrases: pointer, count; three words (12 bytes) each
CHOSEN    equ 0x49F0
ALPHA     equ 0x5160                    ; of windows, and +4 of texts
OPENING   equ 0x51C0                    ; 2 = open, neither opening nor closing
SERVER    equ 0x51DA
BUSY      equ 0x520D
MODE      equ 0x5381                    ; 2 = Word List, 3 = Warp History
PAGE      equ 0x5382                    ; 2 = the list itself

        dd names, input, draw, table - $$       ; offsets for the plugin
        align 16
; The chosen phrase while the Word List is shown. rcx = menu. Returns rax = its words, or 0. Uses rdx
chosen: cmp word [rcx+MODE], 0x0202
        jne .no
        cmp qword [rcx+LISTCAP], -1
        je .no
        mov rax, [rcx+CHOSEN]
        cmp rax, [rcx+LIST+8]
        jae .no
        lea rax, [rax+rax*2]
        shl rax, 2
        add rax, [rcx+LIST]
        ret
.no:    xor eax, eax
        ret

; Looks a phrase up. rax = its words, rcx = menu. Returns rax = its place in the book, or 0. Uses rdx, r8 to r11
find:   mov r8, [rax]
        mov r9d, [rax+8]
        movzx edx, word [rcx+SERVER]
        shl rdx, 32
        or r9, rdx
        mov rax, [notes]
        mov rax, [rax+N_BOOK]
        test rax, rax
        jz .end
        mov r10d, [rax]
        add rax, 8
.next:  sub r10d, 1
        jc .no
        cmp [rax], r8
        jne .other
        cmp [rax+8], r9
        je .end
.other: add rax, 0x28
        jmp .next
.no:    xor eax, eax
.end:   ret

; The rows' texts were just made: strings at [rbp+78h], count [rbp+80h], from the phrases at [rbp-10h], count [rbp-8]
names:  push rsi
        push rdi
        push rbx
        push r12
        sub rsp, 0x20
        mov rsi, [rbp+0x1B0]
        cmp byte [rsi+MODE], 2
        jne .end
        mov rbx, [rbp+0x80]
        cmp rbx, [rbp-8]
        jne .end
        mov rdi, [rbp+0x78]
        mov r12, [rbp-0x10]
.row:   test rbx, rbx
        jz .end
        mov rax, r12
        mov rcx, rsi
        call find
        test rax, rax
        jz .next
        cmp dword [rax+0x10], 0
        je .next                        ; only a description
        mov rcx, [rdi+8]
        mov r8, [rdi]
        mov edx, [rax+0x10]
        mov [rdi+0x10], rdx
        mov rdx, [rax+0x18]
        mov [rdi+8], rdx
        mov qword [rdi], 0              ; no capacity: the game doesn't give this one back to its heap
        test r8, r8
        jz .next
        call free
.next:  add rdi, 0x18
        add r12, 12
        dec rbx
        jmp .row
.end:   add rsp, 0x20
        pop r12
        pop rbx
        pop rdi
        pop rsi
        movups xmm0, [rbp+0x70]
        jmp [names_back]

; A frame of the Chaos Gate's menu. rcx = menu, edx = buttons pressed now, r8d = the same with repeats
input:  push rsi
        push rdi
        push rbx
        push r12
        push r13
        sub rsp, 0x20
        mov rsi, rcx
        mov edi, edx
        mov r12d, r8d
        mov rbx, [notes]
        inc dword [rbx+N_BEAT]
        call chosen
        cmp word [rsi+OPENING], 2
        jne .away
        cmp byte [rsi+BUSY], 0
        jne .away
        test rax, rax
        jz .away
        cmp dword [rbx+N_OPEN], 0
        jne .open
        test dil, dil                   ; square is 80h
        jns .sound
        cmp qword [rbx+N_HINT], 0       ; the plugin is gone
        je .sound
        mov rdx, [rax]
        mov [rbx+N_KEY], rdx
        mov edx, [rax+8]
        mov [rbx+N_KEY+8], edx
        movzx edx, word [rsi+SERVER]
        mov [rbx+N_KEY+12], edx
        mov qword [rbx+N_PAGE], 0
        mov dword [rbx+N_OPEN], 1
        mov dword [rbx+N_SOUND], 0x12
        jmp .none
.open:  mov eax, edi
        or eax, r12d
        jz .none
        movzx eax, di
        mov ecx, r12d
        shl ecx, 16
        or eax, ecx
        mov ecx, [rbx+N_PRESSES]
        and ecx, 15
        mov [rbx+rcx*4+N_QUEUE], eax
        inc dword [rbx+N_PRESSES]
.none:  xor edi, edi                    ; the menu itself sees no button
        xor r12d, r12d
        jmp .sound
.away:  mov dword [rbx+N_OPEN], 0
.sound: mov edx, [rbx+N_SOUND]
        test edx, edx
        jz .game
        mov dword [rbx+N_SOUND], 0
        mov rcx, rsi
        call [sound]
.game:  mov rcx, rsi
        mov edx, edi
        mov r8d, r12d
        add rsp, 0x20
        pop r13
        pop r12
        pop rbx
        pop rdi
        pop rsi
        push rbp
        push r15
        push r14
        jmp [input_back]

; Gives memory back to the game's heap. rcx = memory
free:   push rbx
        sub rsp, 0x20
        mov rbx, rcx
        mov rax, [heap]
        call [rax]
        mov rcx, rax
        xor edx, edx
        mov r8, rbx
        mov rax, [heap_free]
        call [rax]
        add rsp, 0x20
        pop rbx
        ret

; Draws the Chaos Gate's menu. rcx = menu, rdx and r8 = where to draw
V       equ 0x40                        ; the window's parts and look
I       equ 0xC0                        ; walks over the parts
O       equ 0xF0                        ; the finished parts
M       equ 0x110                       ; screen size
draw:   push rbp
        push rsi
        push rdi
        push rbx
        push r12
        sub rsp, 0x140
        mov rbp, rcx
        mov rsi, rdx
        mov rbx, r8
        mov rax, [notes]
        cmp dword [rax+N_OPEN], 0
        je .list
        mov rdi, [rax+N_PAGE]
        test rdi, rdi
        jz .list
        call chosen                     ; the editor stands in for the list
        test rax, rax
        jnz .show
.list:  mov rcx, rbp
        mov rdx, rsi
        mov r8, rbx
        call .game
        mov rcx, rbp
        call chosen
        test rax, rax
        jz .end
        mov rcx, rbp
        call find
        mov rdx, [notes]
        mov rdi, [rdx+N_HINT]
        test rax, rax
        jz .page
        mov rdi, [rax+0x20]
.page:  test rdi, rdi
        jz .end

.show:  mov r12d, [rdi]                 ; rsi, rbx = where to draw, rdi = page, rbp = menu
        lea rax, [rdi+0x10]
        mov [rsp+I], rax
.text:  test r12d, r12d
        jz .window
        mov r10, [rsp+I]
        movss xmm3, [r10]
        mov eax, [r10+4]
        mov [rsp+0x20], eax
        mov eax, [r10+8]
        mov [rsp+0x38], eax
        mov eax, [r10+12]
        mov [rsp+0x30], rax
        mov rax, [r10+16]
        mov [rsp+0x28], rax
        mov rcx, rsi
        mov rdx, rbx
        mov r8d, [rbp+ALPHA+4]
        call [draw_text]
        add qword [rsp+I], 24
        dec r12d
        jmp .text

.window: xor edx, edx
        mov r8d, 0x40*0x78
        call [alloc]
        test rax, rax
        jz .end                         ; no window this frame
        mov [rsp+V+8], rax
        mov qword [rsp+V], 0x40
        xorps xmm0, xmm0
        movups [rsp+V+0x10], xmm0
        movups [rsp+V+0x20], xmm0
        movups [rsp+V+0x30], xmm0       ; also the shift at +38h, or the window lands anywhere
        movups [rsp+V+0x50], xmm0
        movups [rsp+V+0x60], xmm0
        movups [rsp+V+0x68], xmm0
        mov dword [rsp+V+0x28], __float32__(39.0)
        mov eax, [rdi+4]
        mov [rsp+V+0x2C], eax
        mov dword [rsp+V+0x30], __float32__(14.0)
        mov dword [rsp+V+0x34], __float32__(16.0)
        movups xmm0, [cells]
        movups [rsp+V+0x44], xmm0
        mov dword [rsp+V+0x40], 0
        mov dword [rsp+V+0x54], 0x12
        mov eax, [rbp+ALPHA]
        mov [rsp+V+0x5C], eax
        mov word [rsp+V+0x6F], 0x8080
        mov byte [rsp+V+0x71], 0x80
        mov edx, 1
        xor r8d, r8d
        mov eax, 0x031D0602
        call .row
        mov edx, 3
        mov r8d, [rdi+8]
        mov eax, 0x091D0108
        call .row
        mov edx, 2
        xor r8d, r8d
        mov eax, 0x051D0704
        call .row
        cmp dword [rdi+0x0C], 0
        je .plain
        mov eax, [rdi+4]                ; the title sits on the upper edge
        mov dword [rsp+V+0x28], __float32__(39.0)
        mov [rsp+V+0x2C], eax
        lea rcx, [rsp+V]
        lea rdx, [t_title]
        mov r8d, t_title.end - t_title
        call [set_title]
.plain:
        mov rax, [rsp+V+8]
        mov rcx, [rsp+V+0x10]
        mov qword [rsp+V+0x10], 0
        imul rdx, rcx, 0x78
        add rdx, rax
        mov [rsp+I], rax
        mov [rsp+I+8], rdx
        lea rax, [rsp+V]
        mov [rsp+I+0x10], rax
        mov [rsp+I+0x18], rcx
        mov qword [rsp+I+0x20], 0
        lea rcx, [rsp+O]
        lea rdx, [rsp+I]
        call [finish]
        cmp qword [rsp+O+0x10], 0
        je .free
        mov dword [rsp+0x20], __float32__(384.0)
        mov dword [rsp+0x28], __float32__(1.0)
        mov dword [rsp+0x30], 0x3F5B6DB7
        movss xmm3, [width]
        xorps xmm1, xmm1
        xorps xmm2, xmm2
        lea rcx, [rsp+M]
        call [screen]
        mov dword [rsp+0x20], __float32__(1.0)
        lea rax, [rsp+M]
        mov [rsp+0x28], rax
        mov word [rsp+0x30], 0xF2
        mov rcx, [rsp+O+8]
        mov rdx, [rsp+O+0x10]
        mov r8, rsi
        mov r9, rbx
        call [draw_window]
.free:  lea rbx, [rsp+O]
        call .drop
        lea rbx, [rsp+V]
        call .drop
.end:   add rsp, 0x140
        pop r12
        pop rbx
        pop rdi
        pop rsi
        pop rbp
        ret
.game:  push rbp
        push r15
        push r14
        jmp [draw_back]

; A kind of row: edx = its number, r8d = how often, eax = the pieces it is made of. The caller's [rsp+20h] and on are used.
.row:   mov [rsp+8+I], eax
        mov byte [rsp+8+I+4], 0xFF
        mov qword [rsp+8+0x20], 5
        lea rcx, [rsp+8+V]
        lea r9, [rsp+8+I]
        jmp [add_row]

; Frees a list of parts. rbx = the list (capacity, pointer, count)
.drop:  push rsi
        push rdi
        push r12
        sub rsp, 0x20
        mov rdi, [rbx+8]
        mov rsi, [rbx+0x10]
        mov r12, rdi
.part:  test rsi, rsi
        jz .rows
        mov rax, [rdi]
        inc rax
        cmp rax, 1
        jbe .skip                       ; -1 or 0: nothing of its own
        mov rcx, [rdi+8]
        call free
.skip:  add rdi, 0x78
        dec rsi
        jmp .part
.rows:  cmp qword [rbx], 0
        je .out
        mov rcx, r12
        call free
.out:   add rsp, 0x20
        pop r12
        pop rdi
        pop rsi
        ret

        align 16
cells:  dd 0xE, 0x10, 0, 0
width:  dd 512.0
t_title: db "WORD LIST"
.end:
        align 8
table:
notes:          dq 0
sound:          dq 0
alloc:          dq 0
heap:           dq 0
heap_free:      dq 0
draw_text:      dq 0
add_row:        dq 0
set_title:      dq 0
finish:         dq 0
screen:         dq 0
draw_window:    dq 0
names_back:     dq 0
input_back:     dq 0
draw_back:      dq 0
