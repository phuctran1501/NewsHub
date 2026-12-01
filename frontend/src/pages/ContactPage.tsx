import { Check, Clock, Copy, Mail, Send, ShieldCheck } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { SelectDropdown } from '@/components/ui/select'
import { toast } from '@/components/ui/toastManager'
import { useSubmitContactMutation } from '@/features/admin/hooks/useAdminContacts'

const ADMIN_CONTACT_EMAIL = 'admin@gmail.com'
const MAX_MESSAGE_LENGTH = 1500

const TOPIC_OPTIONS = [
  { value: 'Thắc mắc chung về NewsHub', label: 'Thắc mắc chung về NewsHub' },
  { value: 'Hỗ trợ mở khóa tài khoản', label: 'Hỗ trợ mở khóa tài khoản' },
  { value: 'Thẩm định & đăng ký Tòa soạn', label: 'Thẩm định & đăng ký Tòa soạn' },
  { value: 'Khiếu nại nội dung / Bản quyền', label: 'Khiếu nại nội dung / Bản quyền' },
  { value: 'Báo lỗi kỹ thuật hệ thống', label: 'Báo lỗi kỹ thuật hệ thống' },
] as const

function resolveInitialTopic(raw: string | null): string {
  if (raw === 'account-locked') return 'Hỗ trợ mở khóa tài khoản'
  if (raw && TOPIC_OPTIONS.some((opt) => opt.value === raw)) {
    return raw
  }
  return TOPIC_OPTIONS[0].value
}

export function ContactPage() {
  const [searchParams] = useSearchParams()

  const lockedEmailParam = searchParams.get('email')
  const [topic, setTopic] = useState(() => resolveInitialTopic(searchParams.get('topic')))
  const [subject, setSubject] = useState('')
  const [message, setMessage] = useState('')
  const [copiedEmail, setCopiedEmail] = useState(false)
  const [submittedCode, setSubmittedCode] = useState<string | null>(null)

  const submitMutation = useSubmitContactMutation()

  const isValid = subject.trim().length > 0 && message.trim().length >= 10

  async function handleCopyEmail() {
    try {
      await navigator.clipboard.writeText(ADMIN_CONTACT_EMAIL)
      setCopiedEmail(true)
      toast.success('Đã sao chép email quản trị viên', ADMIN_CONTACT_EMAIL)
      window.setTimeout(() => setCopiedEmail(false), 2000)
    } catch {
      toast.error('Không thể sao chép tự động', `Vui lòng sao chép thủ công: ${ADMIN_CONTACT_EMAIL}`)
    }
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!isValid || submitMutation.isPending) return

    const created = await submitMutation.mutateAsync({
      topic,
      subject: subject.trim(),
      message: message.trim(),
      contactEmail: lockedEmailParam,
    })

    const shortCode = `NH-${created.id.slice(0, 8).toUpperCase()}`
    setSubmittedCode(shortCode)
    toast.success(
      'Đã gửi yêu cầu tới Quản trị viên',
      `Mã tiếp nhận ${shortCode}. Ban quản trị sẽ xem xét và phản hồi sớm nhất.`,
    )
  }

  function handleReset() {
    setSubject('')
    setMessage('')
    setSubmittedCode(null)
  }

  return (
    <div className="mx-auto w-full max-w-5xl px-4 py-10 sm:px-6 lg:py-14 space-y-8">
      <header className="space-y-2 border-b border-neutral-border dark:border-dark-border pb-6">
        <h1 className="text-2xl sm:text-3xl font-bold tracking-tight text-neutral-text-main dark:text-dark-text-main">
          Liên hệ Ban Quản trị NewsHub
        </h1>
        <p className="max-w-2xl text-sm text-neutral-text-muted dark:text-dark-text-muted leading-relaxed">
          Gửi câu hỏi, yêu cầu hỗ trợ tài khoản, thẩm định hồ sơ tòa soạn hoặc phản ánh kỹ thuật
          trực tiếp tới hộp thư tiếp nhận của Quản trị viên hệ thống.
        </p>
      </header>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12 items-start">
        <aside className="lg:col-span-5 space-y-4">
          <section className="rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-4">
            <h2 className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Kênh tiếp nhận chính thức
            </h2>

            <div className="space-y-3 text-xs">
              <div className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg/70 dark:bg-dark-bg/60 p-3.5 space-y-2">
                <div className="flex items-center gap-2 font-semibold text-neutral-text-main dark:text-dark-text-main">
                  <Mail size={15} strokeWidth={1.75} className="text-primary dark:text-secondary" />
                  <span>Email Quản trị viên</span>
                </div>
                <div className="flex items-center justify-between gap-2">
                  <span className="font-mono text-xs font-semibold text-primary dark:text-secondary">
                    {ADMIN_CONTACT_EMAIL}
                  </span>
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => void handleCopyEmail()}
                  >
                    {copiedEmail ? (
                      <Check size={13} strokeWidth={1.75} />
                    ) : (
                      <Copy size={13} strokeWidth={1.75} />
                    )}
                    <span>{copiedEmail ? 'Đã chép' : 'Sao chép'}</span>
                  </Button>
                </div>
              </div>

              <div className="flex items-start gap-2.5 text-neutral-text-muted dark:text-dark-text-muted">
                <Clock size={15} strokeWidth={1.75} className="mt-0.5 shrink-0" />
                <div>
                  <p className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                    Thời gian phản hồi
                  </p>
                  <p className="mt-0.5 leading-relaxed">
                    08:00 – 18:00 (Thứ 2 – Thứ 6). Các trường hợp khóa tài khoản hoặc báo cáo vi
                    phạm khẩn cấp được ưu tiên xử lý trong vòng 24 giờ.
                  </p>
                </div>
              </div>

              <div className="flex items-start gap-2.5 text-neutral-text-muted dark:text-dark-text-muted">
                <ShieldCheck size={15} strokeWidth={1.75} className="mt-0.5 shrink-0" />
                <div>
                  <p className="font-semibold text-neutral-text-main dark:text-dark-text-main">
                    Tiếp nhận trực tiếp trên hệ thống
                  </p>
                  <p className="mt-0.5 leading-relaxed">
                    Yêu cầu của bạn sẽ được chuyển thẳng vào Hộp thư Quản trị của{' '}
                    <span className="font-mono">{ADMIN_CONTACT_EMAIL}</span> để theo dõi và phản hồi
                    qua thông báo hệ thống.
                  </p>
                </div>
              </div>
            </div>
          </section>
        </aside>

        <section className="lg:col-span-7 rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-6">
          {submittedCode ? (
            <div className="py-6 space-y-4">
              <div className="inline-flex h-10 w-10 items-center justify-center rounded-full bg-secondary text-primary">
                <Check size={20} strokeWidth={2} />
              </div>
              <div className="space-y-1.5">
                <h2 className="text-lg font-bold text-neutral-text-main dark:text-dark-text-main">
                  Đã gửi yêu cầu tới Quản trị viên
                </h2>
                <p className="text-sm text-neutral-text-muted dark:text-dark-text-muted leading-relaxed">
                  Mã tiếp nhận của bạn là{' '}
                  <strong className="font-mono text-primary dark:text-secondary">
                    {submittedCode}
                  </strong>
                  . Yêu cầu đã được chuyển thẳng vào bảng điều khiển của Quản trị viên (
                  <span className="font-mono">{ADMIN_CONTACT_EMAIL}</span>) để kiểm tra và phản hồi
                  sớm nhất.
                </p>
              </div>

              <div className="pt-2">
                <Button type="button" variant="primary" size="sm" onClick={handleReset}>
                  Gửi yêu cầu khác
                </Button>
              </div>
            </div>
          ) : (
            <form onSubmit={(e) => void handleSubmit(e)} className="space-y-4">
              <h2 className="text-base font-semibold text-neutral-text-main dark:text-dark-text-main">
                Gửi câu hỏi tới Quản trị viên
              </h2>

              <div className="space-y-1.5">
                <span className="block text-xs font-semibold text-neutral-text-main dark:text-dark-text-main">
                  Chủ đề liên hệ
                </span>
                <SelectDropdown
                  value={topic}
                  options={TOPIC_OPTIONS}
                  onValueChange={setTopic}
                  ariaLabel="Chọn chủ đề liên hệ"
                  className="w-full h-10"
                />
              </div>

              <div className="space-y-1.5">
                <label
                  htmlFor="contact-subject"
                  className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
                >
                  Tiêu đề ngắn gọn
                </label>
                <input
                  id="contact-subject"
                  type="text"
                  required
                  maxLength={150}
                  value={subject}
                  onChange={(e) => setSubject(e.target.value)}
                  placeholder="Ví dụ: Yêu cầu kiểm tra trạng thái tài khoản bị khóa"
                  className="w-full h-10 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors"
                />
              </div>

              <div className="space-y-1.5">
                <div className="flex items-center justify-between gap-2">
                  <label
                    htmlFor="contact-message"
                    className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
                  >
                    Nội dung chi tiết
                  </label>
                  <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
                    {message.length}/{MAX_MESSAGE_LENGTH}
                  </span>
                </div>
                <textarea
                  id="contact-message"
                  rows={5}
                  required
                  minLength={10}
                  maxLength={MAX_MESSAGE_LENGTH}
                  value={message}
                  onChange={(e) => setMessage(e.target.value)}
                  placeholder="Mô tả chi tiết thắc mắc hoặc vấn đề bạn đang gặp phải (tối thiểu 10 ký tự)..."
                  className="w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 py-2.5 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors resize-none"
                />
              </div>

              <div className="flex items-center justify-end pt-2">
                <Button
                  type="submit"
                  variant="primary"
                  size="md"
                  isLoading={submitMutation.isPending}
                  disabled={!isValid}
                >
                  <Send size={14} strokeWidth={1.75} />
                  <span>Gửi yêu cầu hỗ trợ</span>
                </Button>
              </div>
            </form>
          )}
        </section>
      </div>
    </div>
  )
}
