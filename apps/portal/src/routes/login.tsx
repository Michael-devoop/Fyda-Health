import { createFileRoute, Link } from '@tanstack/react-router'
import { Button } from '@fyda/ui/components/button'
import {
  CardContent,
  CardFooter,
  CardHeader,
} from '@fyda/ui/components/card'
import { Input } from '@fyda/ui/components/input'
import {
  LoginBrand,
  LoginHeading,
  LoginShell,
  loginInputClassName,
  loginPrimaryButtonClassName,
  loginSecondaryButtonClassName,
} from '@fyda/ui/components/login-shell'
import { cn } from '@fyda/ui/lib/utils'

export const Route = createFileRoute('/login')({
  component: LoginPage,
})

function LoginPage() {
  return (
    <LoginShell footerText="Protected patient portal">
      <CardHeader className="space-y-4 p-6 sm:p-8 sm:pb-6">
        <LoginBrand />
        <LoginHeading title="Login" />
      </CardHeader>

      <CardContent className="px-6 pb-6 sm:px-8">
        <form
          id="portal-login-form"
          className="space-y-4"
          onSubmit={(event) => event.preventDefault()}
        >
          <div className="space-y-1.5">
            <label
              htmlFor="phone"
              className="text-sm font-medium text-[#0F2740]"
            >
              Phone number
            </label>
            <Input
              id="phone"
              name="phone"
              type="tel"
              autoComplete="tel"
              placeholder="0911223344"
              className={loginInputClassName}
            />
          </div>
        </form>
      </CardContent>

      <CardFooter className="flex items-center gap-3 px-6 pt-0 pb-6 sm:px-8 sm:pb-8">
        <Button
          variant="outline"
          size="lg"
          className={cn(loginSecondaryButtonClassName, 'flex-1')}
          asChild
        >
          <Link to="/">Back to home</Link>
        </Button>
        <Button
          type="submit"
          form="portal-login-form"
          size="lg"
          className={cn(loginPrimaryButtonClassName, 'flex-1')}
        >
          Continue
        </Button>
      </CardFooter>
    </LoginShell>
  )
}
